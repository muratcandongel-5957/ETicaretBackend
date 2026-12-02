namespace ECommerce.Application.Abstractions.Services;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
