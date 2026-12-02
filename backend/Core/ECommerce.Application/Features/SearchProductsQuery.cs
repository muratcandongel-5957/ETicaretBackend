using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Application.Messaging;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Features;

public sealed record SearchProductsQuery(ProductSearchQuery Query) : IQuery<ProductSearchPage>;
public sealed class SearchProductsQueryHandler(IProductSearchIndex service) : IRequestHandler<SearchProductsQuery, ProductSearchPage>
{
    public Task<ProductSearchPage> Handle(SearchProductsQuery r, CancellationToken cancellationToken) =>
        service.SearchAsync(r.Query, cancellationToken);
}
