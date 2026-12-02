using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record UpdateProductCommand(Guid Id, Product Changes) : ICommand<Product?>;
public sealed class UpdateProductCommandHandler(ICommerceWriteService service, IProductSideEffects effects,
    IProductChangePublisher publisher) : IRequestHandler<UpdateProductCommand, Product?>
{
    public async Task<Product?> Handle(UpdateProductCommand r, CancellationToken cancellationToken)
    {
        var product = await service.UpdateProductAsync(r.Id, r.Changes, cancellationToken);
        if (product is not null)
        {
            await effects.SavedAsync(product, cancellationToken);
            await publisher.PublishAsync(product.Id, ProductChange.Updated);
        }
        return product;
    }
}
