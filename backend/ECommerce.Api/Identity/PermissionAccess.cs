using System.Security.Claims;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Identity;

public sealed record EndpointPermission(string Key, string Label, string Endpoint);

public static class Permissions
{
    public const string Admin = "admin";
    public const string ProductRead = "products.read";
    public const string ProductCreate = "products.create";
    public const string ProductUpdate = "products.update";
    public const string ProductDelete = "products.delete";
    public const string ProductStock = "products.stock";
    public const string OrderRead = "orders.read";
    public const string OrderWrite = "orders.write";
    public const string OrderComplete = "orders.complete";
    public const string CustomerRead = "customers.read";
    public const string CustomerWrite = "customers.write";

    public static readonly EndpointPermission[] Endpoints = [
        new(ProductRead, "Yönetimde ürünleri görüntüle", "GET /api/products/manage/paged · QR"),
        new(ProductCreate, "Ürün oluştur", "POST /api/products"),
        new(ProductUpdate, "Ürün ve görselleri düzenle", "PUT /api/products/{id} · POST /api/products/images/{id}"),
        new(ProductDelete, "Ürün sil", "DELETE /api/products/{id}"),
        new(ProductStock, "QR ile stok güncelle", "GET /api/products/{id}/inventory · PUT /api/products/{id}/stock"),
        new(OrderRead, "Siparişleri görüntüle", "GET /api/orders · /hubs/orders"),
        new(OrderWrite, "Sipariş ekle ve düzenle", "POST /api/orders · PUT /api/orders/{id}"),
        new(OrderComplete, "Siparişi tamamla", "POST /api/orders/{id}/complete"),
        new(CustomerRead, "Müşterileri görüntüle", "GET /api/customers"),
        new(CustomerWrite, "Müşteri ekle ve düzenle", "POST /api/customers · PUT /api/customers/{id}")
    ];
}

public sealed class RolePermissionFilter(string permission) : AuthorizeAttribute(permission);

internal sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class PermissionAccess(IdentityContext db)
{
    public async Task<string[]> GetAsync(ClaimsPrincipal principal, CancellationToken ct)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return [];
        var roles = from membership in db.UserRoles
                    join role in db.Roles on membership.RoleId equals role.Id
                    where membership.UserId == userId
                    select role;
        if (await roles.AnyAsync(role => role.NormalizedName == "ADMIN", ct))
            return [Permissions.Admin, .. Permissions.Endpoints.Select(endpoint => endpoint.Key)];

        return await (from role in roles
                      join grant in db.RolePermissions on role.Id equals grant.RoleId
                      select grant.Permission).Distinct().OrderBy(key => key).ToArrayAsync(ct);
    }
}

internal sealed class PermissionHandler(PermissionAccess access) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true) return;
        var ct = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        if ((await access.GetAsync(context.User, ct)).Contains(requirement.Permission))
            context.Succeed(requirement);
    }
}
