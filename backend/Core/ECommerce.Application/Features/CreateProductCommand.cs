using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record CreateProductCommand(Product Product) : ICommand<Product>;
public sealed class CreateProductCommandHandler(IProductService service, IProductSideEffects effects) : IRequestHandler<CreateProductCommand, Product>
{
    public async Task<Product> Handle(CreateProductCommand r, CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(r.Product, cancellationToken);
        await effects.SavedAsync(product, cancellationToken);
        return product;
    }
}
