using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record GetProductsPageQuery(int Page, int PageSize) : IQuery<PagedResult<Product>>;
public sealed class GetProductsPageQueryHandler(IProductService service) : IRequestHandler<GetProductsPageQuery, PagedResult<Product>>
{
    public Task<PagedResult<Product>> Handle(GetProductsPageQuery r, CancellationToken cancellationToken) =>
        service.GetProductsPageAsync(r.Page, r.PageSize, cancellationToken);
}
