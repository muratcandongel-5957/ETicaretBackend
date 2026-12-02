using ECommerce.Application.Repositories.Product;
using ECommerce.Persistence.Contexts;

namespace ECommerce.Persistence.Repositories.Product;

/// <summary>Genel okuma işlemlerini Product türüne bağlar.</summary>
public sealed class ProductReadRepository(ECommerceDbContext dbContext)
    : ReadRepository<ECommerce.Domain.Entities.Product>(dbContext), IProductReadRepository
{
}
