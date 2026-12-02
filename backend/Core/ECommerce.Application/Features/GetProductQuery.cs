using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetProductQuery(Guid Id) : IQuery<Product?>;
public sealed class GetProductQueryHandler(IProductService service) : IRequestHandler<GetProductQuery, Product?>
{
    public Task<Product?> Handle(GetProductQuery r, CancellationToken cancellationToken) =>
        service.GetProductAsync(r.Id, cancellationToken);
}
