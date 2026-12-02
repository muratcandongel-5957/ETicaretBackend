using System.ComponentModel.DataAnnotations;

namespace ECommerce.Api.Contracts;

public sealed class ProductSearchRequest : ProductPageRequest
{
    [MaxLength(200)]
    public string? Name { get; init; }

    [Range(0, long.MaxValue)]
    public long? MinPrice { get; init; }

    [Range(0, long.MaxValue)]
    public long? MaxPrice { get; init; }

    public bool InStock { get; init; }
}
