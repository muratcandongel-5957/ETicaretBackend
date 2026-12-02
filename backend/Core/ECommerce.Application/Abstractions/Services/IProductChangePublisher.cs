namespace ECommerce.Application.Abstractions.Services;

public enum ProductChange
{
    Created,
    Updated,
    Deleted
}

public interface IProductChangePublisher
{
    Task PublishAsync(Guid productId, ProductChange change);
}
