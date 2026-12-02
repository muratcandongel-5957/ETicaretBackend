using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ECommerce.Application.Abstractions.Services;
using Microsoft.Extensions.Configuration;

namespace ECommerce.Infrastructure.Services;

/// <summary>Elasticsearch REST API üzerinden ürün indeksini yönetir.</summary>
public sealed class ElasticsearchProductSearchIndex(HttpClient client, IConfiguration configuration) : IProductSearchIndex
{
    private readonly string index = ValidateIndex(configuration["Search:IndexName"] ?? "products-v1");
    public bool Enabled => configuration.GetValue<bool>("Search:Enabled");

    public async Task RecreateAsync(CancellationToken cancellationToken = default)
    {
        EnsureEnabled();
        using var delete = await client.DeleteAsync(index, cancellationToken);
        if (delete.StatusCode != HttpStatusCode.NotFound)
            await EnsureSuccess(delete, cancellationToken);

        var definition = new
        {
            settings = new { number_of_shards = 1, number_of_replicas = 0 },
            mappings = new
            {
                properties = new
                {
                    id = new { type = "keyword" },
                    name = new { type = "text", analyzer = "turkish", fields = new { keyword = new { type = "keyword", ignore_above = 256 } } },
                    stock = new { type = "integer" },
                    price = new { type = "long" },
                    createdDate = new { type = "date" },
                    updatedDate = new { type = "date" }
                }
            }
        };
        using var create = await client.PutAsJsonAsync(index, definition, cancellationToken);
        await EnsureSuccess(create, cancellationToken);
    }

    public async Task UpsertAsync(ProductSearchDocument product, bool waitForRefresh = true,
        CancellationToken cancellationToken = default)
    {
        EnsureEnabled();
        using var response = await client.PutAsJsonAsync($"{index}/_doc/{product.Id:N}?refresh={(waitForRefresh ? "wait_for" : "false")}", product,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
        await EnsureSuccess(response, cancellationToken);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        EnsureEnabled();
        using var response = await client.PostAsync($"{index}/_refresh", null, cancellationToken);
        await EnsureSuccess(response, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureEnabled();
        using var response = await client.DeleteAsync($"{index}/_doc/{id:N}?refresh=wait_for", cancellationToken);
        if (response.StatusCode != HttpStatusCode.NotFound)
            await EnsureSuccess(response, cancellationToken);
    }

    public async Task<ProductSearchPage> SearchAsync(ProductSearchQuery query, CancellationToken cancellationToken = default)
    {
        EnsureEnabled();
        var filters = new List<object>();
        if (query.MinPrice is not null || query.MaxPrice is not null)
        {
            var bounds = new Dictionary<string, long>();
            if (query.MinPrice is long min) bounds["gte"] = min;
            if (query.MaxPrice is long max) bounds["lte"] = max;
            filters.Add(new { range = new { price = bounds } });
        }
        if (query.InStock) filters.Add(new { range = new { stock = new { gt = 0 } } });

        var text = query.Name?.Trim();
        object must = string.IsNullOrWhiteSpace(text)
            ? new { match_all = new { } }
            : new { match = new { name = new { query = text, @operator = "and" } } };
        var payload = new
        {
            from = (query.Page - 1) * query.PageSize,
            size = query.PageSize,
            track_total_hits = true,
            query = new { @bool = new { must, filter = filters } },
            sort = string.IsNullOrWhiteSpace(text)
                ? new object[] { new Dictionary<string, object> { ["name.keyword"] = "asc" }, new Dictionary<string, object> { ["id"] = "asc" } }
                : new object[] { new Dictionary<string, object> { ["_score"] = "desc" }, new Dictionary<string, object> { ["id"] = "asc" } }
        };
        using var response = await client.PostAsJsonAsync($"{index}/_search", payload, cancellationToken);
        await EnsureSuccess(response, cancellationToken);
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
            cancellationToken: cancellationToken);
        var hits = json.RootElement.GetProperty("hits");
        var total = hits.GetProperty("total").GetProperty("value").GetInt64();
        var items = hits.GetProperty("hits").EnumerateArray()
            .Select(hit => hit.GetProperty("_source").Deserialize<ProductSearchDocument>(new JsonSerializerOptions(JsonSerializerDefaults.Web))!)
            .ToArray();
        return new ProductSearchPage(items, total, query.Page, query.PageSize);
    }

    private void EnsureEnabled()
    {
        if (!Enabled) throw new InvalidOperationException("Elasticsearch araması etkin değil.");
    }

    private static string ValidateIndex(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Any(c => !char.IsAsciiLetterLower(c) && !char.IsDigit(c) && c is not '-' and '_'))
            throw new InvalidOperationException("Search:IndexName yalnızca küçük harf, rakam, - ve _ içermelidir.");
        return value;
    }

    private static async Task EnsureSuccess(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException($"Elasticsearch {(int)response.StatusCode}: {body[..Math.Min(body.Length, 500)]}");
    }
}
