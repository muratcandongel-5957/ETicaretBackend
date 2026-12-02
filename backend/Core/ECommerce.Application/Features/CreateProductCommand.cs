using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record CreateProductCommand(Product Product) : ICommand<Product>;
public sealed class CreateProductCommandHandler(IProductService service, IProductSideEffects effects,
    IProductChangePublisher publisher) : IRequestHandler<CreateProductCommand, Product>
{
    public async Task<Product> Handle(CreateProductCommand r, CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(r.Product, cancellationToken);
        await effects.SavedAsync(product, cancellationToken);
        await publisher.PublishAsync(product.Id, ProductChange.Created);
        return product;
    }
}
