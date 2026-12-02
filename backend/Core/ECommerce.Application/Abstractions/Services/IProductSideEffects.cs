using ECommerce.Domain.Entities;
namespace ECommerce.Application.Abstractions.Services;
public interface IProductSideEffects
{
    Task SavedAsync(Product product, CancellationToken ct);
    Task DeletedAsync(Guid id, CancellationToken ct);
}
