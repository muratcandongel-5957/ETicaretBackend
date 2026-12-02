using ECommerce.Application.Abstractions.Services;
using ECommerce.Application.Abstractions.Storage;
using ECommerce.Infrastructure.Services;
using ECommerce.Infrastructure.Storage;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure;

/// <summary>Infrastructure servislerini kaydeder.</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IFileService, FileService>();
        services.AddScoped<IProductSideEffects, ProductSideEffects>();
        var provider = configuration["Storage:Provider"]?.Trim();
        switch (provider?.ToLowerInvariant())
        {
            case null or "" or "local":
                services.AddSingleton<IStorage, LocalStorage>();
                break;
            case "azure":
                var connectionString = configuration["Storage:Azure:ConnectionString"];
                var containerName = configuration["Storage:Azure:ContainerName"];
                if (string.IsNullOrWhiteSpace(connectionString) ||
                    string.IsNullOrWhiteSpace(containerName))
                    throw new InvalidOperationException(
                        "Azure depolama için Storage:Azure:ConnectionString ve " +
                        "Storage:Azure:ContainerName ayarlanmalıdır.");

                services.AddSingleton<IStorage>(serviceProvider =>
                    new AzureBlobStorage(
                        new BlobServiceClient(connectionString)
                            .GetBlobContainerClient(containerName),
                        serviceProvider.GetRequiredService<ILogger<AzureBlobStorage>>()));
                break;
            case "aws" or "google":
                throw new NotSupportedException(
                    $"{provider} depolama sağlayıcısı için yapılandırma alanı ayrıldı; " +
                    "IStorage uyarlaması henüz eklenmedi. Local veya Azure seçin.");
            default:
                throw new InvalidOperationException(
                    $"Bilinmeyen Storage:Provider değeri: {provider}.");
        }
        services.AddHttpClient<IHttpClientService, HttpClientService>(client =>
            client.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<IProductSearchIndex, ElasticsearchProductSearchIndex>(client =>
        {
            var url = configuration["Search:Url"] ?? "http://localhost:9200";
            client.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(20);
            var apiKey = configuration["Search:ApiKey"];
            if (!string.IsNullOrWhiteSpace(apiKey))
                client.DefaultRequestHeaders.Authorization = new("ApiKey", apiKey);
        });
        return services;
    }
}
