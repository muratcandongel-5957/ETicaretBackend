using ECommerce.Application.Repositories.Product;
using ECommerce.Persistence.Contexts;

namespace ECommerce.Persistence.Repositories.Product;

/// <summary>Genel yazma işlemlerini Product türüne bağlar.</summary>
public sealed class ProductWriteRepository(ECommerceDbContext dbContext)
    : WriteRepository<ECommerce.Domain.Entities.Product>(dbContext), IProductWriteRepository
{
}
