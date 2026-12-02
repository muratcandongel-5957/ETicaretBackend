using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Repositories;
using ECommerce.Application.Repositories.Product;
using ECommerce.Persistence.Contexts;
using ECommerce.Persistence.Interceptors;
using ECommerce.Persistence.Repositories;
using ECommerce.Persistence.Repositories.Product;
using ECommerce.Persistence.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Persistence;

/// <summary>
/// PostgreSQL ve veri erişimiyle ilgili somut bağımlılıkları Persistence katmanında toplar.
/// API bu sınıfı çağırır; Application ve Domain veri erişim teknolojisini bilmez.
/// </summary>
public static class ServiceRegistration
{
    /// <summary>DbContext, generic repository'ler ve ürün uyarlamalarını kaydeder.</summary>
    public static IServiceCollection AddPersistenceServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ChangeTrackingInterceptor>();
        services.AddDbContext<ECommerceDbContext>((provider, options) =>
            options.UseNpgsql(configuration.GetConnectionString("Postgres"))
                .AddInterceptors(provider.GetRequiredService<ChangeTrackingInterceptor>()));
        services.AddScoped(typeof(IReadRepository<>), typeof(ReadRepository<>));
        services.AddScoped(typeof(IWriteRepository<>), typeof(WriteRepository<>));
        services.AddScoped<IProductReadRepository, ProductReadRepository>();
        services.AddScoped<IProductWriteRepository, ProductWriteRepository>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductImageService, ProductImageService>();
        services.AddScoped<ICommerceWriteService, CommerceWriteService>();
        services.AddScoped<ICommerceReadService, CommerceReadService>();
        services.AddScoped<IBasketService, BasketService>();

        return services;
    }
}
