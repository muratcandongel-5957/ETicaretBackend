using ECommerce.Persistence.Contexts;
using ECommerce.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ECommerce.Persistence;

/// <summary>
/// EF Core migration komutları için DbContext oluşturur; API sunucusunu başlatması gerekmez.
/// Bağlantı bilgisini aynı katmandaki Configuration sınıfından alır.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ECommerceDbContext>
{
    public ECommerceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ECommerceDbContext>()
            .UseNpgsql(Configuration.GetConnectionString())
            .AddInterceptors(new ChangeTrackingInterceptor())
            .Options;
        return new ECommerceDbContext(options);
    }
}
