using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetProductsQuery() : IQuery<IReadOnlyList<Product>>;
public sealed class GetProductsQueryHandler(IProductService service) : IRequestHandler<GetProductsQuery, IReadOnlyList<Product>>
{
    public Task<IReadOnlyList<Product>> Handle(GetProductsQuery r, CancellationToken cancellationToken) =>
        service.GetProductsAsync(cancellationToken);
}
