namespace ECommerce.Application.Abstractions.Services;

/// <summary>Harici HTTP servislerinden JSON veri okuma ve gönderme sözleşmesi.</summary>
public interface IHttpClientService
{
    Task<TResponse> GetAsync<TResponse>(Uri endpoint, CancellationToken cancellationToken = default);

    Task<TResponse> PostAsync<TRequest, TResponse>(
        Uri endpoint, TRequest body, CancellationToken cancellationToken = default);

    Task<TResponse> PutAsync<TRequest, TResponse>(
        Uri endpoint, TRequest body, CancellationToken cancellationToken = default);
}
