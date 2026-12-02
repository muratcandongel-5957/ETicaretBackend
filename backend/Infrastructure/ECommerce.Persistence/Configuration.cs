using System.Text.Json;

namespace ECommerce.Persistence;

/// <summary>
/// EF Core komutlarının tasarım zamanında PostgreSQL bağlantı bilgisini bulmasını sağlar.
/// Çalışan API bağlantıyı kendi IConfiguration nesnesinden alır.
/// </summary>
internal static class Configuration
{
    /// <summary>Önce ortam değişkenini, ardından yerel geliştirme ayarını okur.</summary>
    internal static string GetConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
            ?? ReadLocalConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Postgres bağlantısı bulunamadı. ConnectionStrings__Postgres ortam değişkenini ayarlayın.");
        }

        return connectionString;
    }

    private static string? ReadLocalConnectionString()
    {
        for (var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
             directory is not null;
             directory = directory.Parent)
        {
            foreach (var relativePath in new[]
                     {
                         Path.Combine("backend", "ECommerce.Api", "appsettings.Development.local.json"),
                         Path.Combine("ECommerce.Api", "appsettings.Development.local.json"),
                         "appsettings.Development.local.json"
                     })
            {
                var path = Path.Combine(directory.FullName, relativePath);
                if (!File.Exists(path))
                {
                    continue;
                }

                using var document = JsonDocument.Parse(File.ReadAllText(path));
                return document.RootElement.GetProperty("ConnectionStrings")
                    .GetProperty("Postgres").GetString();
            }
        }

        return null;
    }
}
