using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace ECommerce.Persistence.Identity;
public sealed class IdentityContext(DbContextOptions<IdentityContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<RolePermission>(grant =>
        {
            grant.HasKey(item => new { item.RoleId, item.Permission });
            grant.Property(item => item.Permission).HasMaxLength(100);
            grant.HasOne<IdentityRole<Guid>>().WithMany().HasForeignKey(item => item.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<RefreshSession>(session => {
            session.ToTable("RefreshSessions");
            session.HasKey(s => s.Id);
            session.Property(s => s.TokenHash).HasMaxLength(64).IsRequired();
            session.Property(s => s.SecurityStamp).HasMaxLength(256).IsRequired();
            session.HasIndex(s => s.TokenHash).IsUnique();
            session.HasIndex(s => s.FamilyId);
            session.HasIndex(s => s.ExpiresAt);
            session.HasOne<AppUser>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
