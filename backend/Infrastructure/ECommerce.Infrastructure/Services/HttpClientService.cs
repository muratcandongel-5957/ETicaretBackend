using System.Net.Http.Json;
using System.Text.Json;
using ECommerce.Application.Abstractions.Services;

namespace ECommerce.Infrastructure.Services;

/// <summary>IHttpClientFactory tarafından yönetilen dış servis istemcisi.</summary>
public sealed class HttpClientService(HttpClient httpClient) : IHttpClientService
{
    public async Task<TResponse> GetAsync<TResponse>(
        Uri endpoint, CancellationToken cancellationToken = default)
    {
        ValidateEndpoint(endpoint);
        using var response = await httpClient.GetAsync(endpoint, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    public async Task<TResponse> PostAsync<TRequest, TResponse>(
        Uri endpoint, TRequest body, CancellationToken cancellationToken = default)
    {
        ValidateEndpoint(endpoint);
        using var response = await httpClient.PostAsJsonAsync(endpoint, body, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    public async Task<TResponse> PutAsync<TRequest, TResponse>(
        Uri endpoint, TRequest body, CancellationToken cancellationToken = default)
    {
        ValidateEndpoint(endpoint);
        using var response = await httpClient.PutAsJsonAsync(endpoint, body, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private static async Task<TResponse> ReadResponseAsync<TResponse>(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken)
            ?? throw new JsonException("HTTP yanıtı boş JSON içeriyor.");
    }

    private static void ValidateEndpoint(Uri endpoint)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (!endpoint.IsAbsoluteUri ||
            (endpoint.Scheme != Uri.UriSchemeHttp && endpoint.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("HTTP endpoint mutlak http/https URI olmalıdır.", nameof(endpoint));
        }
    }
}
