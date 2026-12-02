using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ECommerce.Api.Identity;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Controllers;

public sealed record RoleInput([Required, StringLength(80)] string Name);
public sealed record GrantedPermissions([Required, MaxLength(40)] string[] Keys);
public sealed record UserRolesInput([Required, MaxLength(40)] Guid[] RoleIds);

[ApiController]
[Route("api/access")]
[Authorize]
public sealed class AccessController(IdentityContext db, RoleManager<IdentityRole<Guid>> roles,
    PermissionAccess permissions) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) => Ok(await permissions.GetAsync(User, ct));

    [RolePermissionFilter(Permissions.Admin)]
    [HttpGet("endpoints")]
    public IActionResult Endpoints() => Ok(Permissions.Endpoints);

    [RolePermissionFilter(Permissions.Admin)]
    [HttpGet("roles")]
    public async Task<IActionResult> ListRoles(CancellationToken ct)
    {
        var allRoles = await db.Roles.OrderBy(role => role.Name).ToListAsync(ct);
        var grants = (await db.RolePermissions.AsNoTracking().ToListAsync(ct)).ToLookup(grant => grant.RoleId);
        return Ok(allRoles.Select(role => new {
            id = role.Id, name = role.Name, system = role.NormalizedName == "ADMIN",
            permissions = grants[role.Id].Select(grant => grant.Permission)
        }));
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole(RoleInput input)
    {
        var role = new IdentityRole<Guid>(input.Name.Trim()) { Id = Guid.NewGuid() };
        return IdentityResponse(await roles.CreateAsync(role));
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpPut("roles/{id:guid}")]
    public async Task<IActionResult> RenameRole(Guid id, RoleInput input)
    {
        var role = await roles.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (role.NormalizedName == "ADMIN") return Conflict(new { message = "Admin rolü değiştirilemez." });
        role.Name = input.Name.Trim();
        return IdentityResponse(await roles.UpdateAsync(role));
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpDelete("roles/{id:guid}")]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        var role = await roles.FindByIdAsync(id.ToString());
        if (role is null) return NotFound();
        if (role.NormalizedName == "ADMIN") return Conflict(new { message = "Admin rolü silinemez." });
        return IdentityResponse(await roles.DeleteAsync(role));
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpPut("roles/{id:guid}/permissions")]
    public async Task<IActionResult> SetPermissions(Guid id, GrantedPermissions input, CancellationToken ct)
    {
        var keys = input.Keys.Distinct(StringComparer.Ordinal).ToArray();
        if (keys.Any(key => !Permissions.Endpoints.Any(endpoint => endpoint.Key == key)))
            return BadRequest(new { message = "Bilinmeyen yetki seçildi." });
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockAccessChangesAsync(ct);
        var role = await db.Roles.FindAsync([id], ct);
        if (role is null) return NotFound();
        if (role.NormalizedName == "ADMIN") return Conflict(new { message = "Admin bütün yetkilere sahiptir." });

        await db.RolePermissions.Where(grant => grant.RoleId == id).ExecuteDeleteAsync(ct);
        db.RolePermissions.AddRange(keys.Select(key => new RolePermission { RoleId = id, Permission = key }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpGet("users")]
    public async Task<IActionResult> ListUsers([FromQuery, Range(1, 100000)] int page = 1,
        [FromQuery, StringLength(100)] string? search = null, CancellationToken ct = default)
    {
        const int pageSize = 20;
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(user => user.NormalizedEmail != null && user.NormalizedEmail.Contains(term)
                || user.FullName.ToUpper().Contains(term));
        }
        var total = await query.CountAsync(ct);
        var users = await query.OrderBy(user => user.FullName).ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(user => new { user.Id, user.Email, user.FullName }).ToListAsync(ct);
        var ids = users.Select(user => user.Id).ToArray();
        var memberships = (await db.UserRoles.Where(link => ids.Contains(link.UserId)).ToListAsync(ct))
            .ToLookup(link => link.UserId);
        return Ok(new { items = users.Select(user => new {
            user.Id, user.Email, user.FullName, roleIds = memberships[user.Id].Select(link => link.RoleId)
        }), total, pageSize });
    }

    [RolePermissionFilter(Permissions.Admin)]
    [HttpPut("users/{id:guid}/roles")]
    public async Task<IActionResult> SetRoles(Guid id, UserRolesInput input, CancellationToken ct)
    {
        var roleIds = input.RoleIds.Distinct().ToArray();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockAccessChangesAsync(ct);
        if (!(await permissions.GetAsync(User, ct)).Contains(Permissions.Admin)) return Forbid();
        if (!await db.Users.AnyAsync(user => user.Id == id, ct)) return NotFound();
        if (await db.Roles.CountAsync(role => roleIds.Contains(role.Id), ct) != roleIds.Length)
            return BadRequest(new { message = "Bilinmeyen rol seçildi." });

        var adminId = await db.Roles.Where(role => role.NormalizedName == "ADMIN").Select(role => role.Id).SingleAsync(ct);
        if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString() && !roleIds.Contains(adminId))
            return Conflict(new { message = "Kendi Admin rolünüzü kaldıramazsınız." });

        await db.UserRoles.Where(link => link.UserId == id).ExecuteDeleteAsync(ct);
        db.UserRoles.AddRange(roleIds.Select(roleId => new IdentityUserRole<Guid> { UserId = id, RoleId = roleId }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return NoContent();
    }

    private Task<int> LockAccessChangesAsync(CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(42002, 1)", ct);

    private IActionResult IdentityResponse(IdentityResult result) => result.Succeeded ? NoContent()
        : BadRequest(new { message = string.Join(" ", result.Errors.Select(error => error.Description)) });
}
