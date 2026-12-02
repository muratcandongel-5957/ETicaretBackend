using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.Contracts;

public class ProductPageRequest
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 10;
}

public sealed record ProductPageResponse(
    IReadOnlyList<ProductResponse> Items, int TotalCount, int Page, int PageSize);
