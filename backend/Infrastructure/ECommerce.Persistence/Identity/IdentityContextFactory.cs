using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace ECommerce.Persistence.Identity;
public sealed class IdentityContextFactory : IDesignTimeDbContextFactory<IdentityContext>
{
    public IdentityContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<IdentityContext>().UseNpgsql(Configuration.GetConnectionString()).Options);
}
