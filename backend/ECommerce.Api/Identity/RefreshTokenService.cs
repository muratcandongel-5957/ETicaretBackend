using System.Security.Cryptography;
using System.Text;
using ECommerce.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace ECommerce.Api.Identity;

public sealed class RefreshTokenService(IdentityContext db, UserManager<AppUser> users,
    AuthService auth)
{
    public async Task<AuthResult> RotateAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256)
            return AuthService.Failure("Oturum yenilenemedi.");
        var hash = Hash(token);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var session = await db.RefreshSessions.AsNoTracking().SingleOrDefaultAsync(s => s.TokenHash == hash, ct);
        if (session is null) return AuthService.Failure("Oturum yenilenemedi.");
        await LockFamilyAsync(session.FamilyId, ct);
        session = await db.RefreshSessions.AsNoTracking().SingleAsync(s => s.Id == session.Id, ct);
        var now = DateTime.UtcNow;
        var user = await users.FindByIdAsync(session.UserId.ToString());
        if (session.RevokedAt is not null || session.ExpiresAt <= now || user is null ||
            user.SecurityStamp != session.SecurityStamp || await users.IsLockedOutAsync(user))
        {
            await RevokeFamilyAsync(session.FamilyId, ct);
            await transaction.CommitAsync(ct);
            return AuthService.Failure("Oturum sona erdi. Yeniden giriş yapın.");
        }
        // Tek kullanımlık token atomik olarak tüketilir; aynı anda iki kez döndürülemez.
        var consumed = await db.RefreshSessions.Where(s => s.Id == session.Id && s.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.RevokedAt, now), ct);
        if (consumed != 1)
        {
            await RevokeFamilyAsync(session.FamilyId, ct);
            await transaction.CommitAsync(ct);
            return AuthService.Failure("Oturum sona erdi. Yeniden giriş yapın.");
        }
        var result = await auth.IssueAsync(user!, session.FamilyId, session.ExpiresAt, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task RevokeAsync(string? token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 256) return;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var hash = Hash(token);
        var family = await db.RefreshSessions.Where(s => s.TokenHash == hash)
            .Select(s => (Guid?)s.FamilyId).SingleOrDefaultAsync(ct);
        if (family is Guid id)
        {
            await LockFamilyAsync(id, ct);
            await RevokeFamilyAsync(id, ct);
        }
        await transaction.CommitAsync(ct);
    }
    // PostgreSQL transaction kilidi, aynı oturum zincirindeki rotate/replay/logout işlemlerini sıralar.
    private Task<int> LockFamilyAsync(Guid id, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({BitConverter.ToInt64(id.ToByteArray(), 0)})", ct);
    private Task<int> RevokeFamilyAsync(Guid id, CancellationToken ct) =>
        db.RefreshSessions.Where(s => s.FamilyId == id && s.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(s => s.RevokedAt, DateTime.UtcNow), ct);
    public static string CreateToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
