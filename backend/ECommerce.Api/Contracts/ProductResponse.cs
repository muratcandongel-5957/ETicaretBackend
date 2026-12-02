namespace ECommerce.Api.Contracts;

/// <summary>
/// Domain navigasyonları yerine kararlı bir HTTP yanıtı döndürür; döngüsel ilişki oluşmaz.
/// </summary>
public sealed record ProductResponse(Guid Id, string Name, int Stock, long Price, DateTime CreatedDate, DateTime? UpdatedDate);
