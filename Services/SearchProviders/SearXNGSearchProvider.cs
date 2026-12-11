
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.SearchProviders;

public class SearXNGSearchProvider : ISearchProvider
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private readonly Uri _instanceUri;

    public string Name => "SearXNG";

    public SearXNGSearchProvider(string instanceUrl)
    {
        if (!Uri.TryCreate(
                instanceUrl,
                UriKind.Absolute,
                out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
             !(uri.Scheme == Uri.UriSchemeHttp &&
               uri.IsLoopback)))
        {
            throw new ArgumentException(
                "La instancia SearXNG debe utilizar HTTPS, " +
                "o HTTP si está alojada localmente."
            );
        }

        _instanceUri = new Uri(
            uri.AbsoluteUri.TrimEnd('/') + "/"
        );
    }

    // Método anterior: mantiene compatibilidad.
    public async Task<List<WebSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var results = await SearchAsync(
            new SearchRequest
            {
                Query = query
            },
            cancellationToken
        );

        return results.Select(result => new WebSearchResult
        {
            Title = result.Title,
            Url = result.Url,
            Content = result.Content
        }).ToList();
    }

    // Nuevo método: búsqueda estructurada.
    public async Task<List<SearchResult>> SearchAsync(
        SearchRequest searchRequest,
        CancellationToken cancellationToken = default)
    {
        if (searchRequest == null)
            throw new ArgumentNullException(nameof(searchRequest));

        if (string.IsNullOrWhiteSpace(searchRequest.Query))
            throw new ArgumentException(
                "La consulta no puede estar vacía."
            );

        string query = searchRequest.Query.Trim();

        if (query.Length > 400)
            throw new ArgumentException(
                "La consulta no puede superar los 400 caracteres."
            );

        var parameters = new List<string>
        {
            "format=json",
            "q=" + Uri.EscapeDataString(query),
            "categories=" + GetCategory(searchRequest.Intent)
        };

        string timeRange = GetTimeRange(searchRequest.Recency);

        if (!string.IsNullOrEmpty(timeRange))
        {
            parameters.Add(
                "time_range=" + timeRange
            );
        }

        if (!string.IsNullOrWhiteSpace(searchRequest.Language))
        {
            parameters.Add(
                "language=" +
                Uri.EscapeDataString(searchRequest.Language.Trim())
            );
        }

        var searchUri = new Uri(
            _instanceUri,
            "search?" + string.Join("&", parameters)
        );

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            searchUri
        );

        request.Headers.Accept.ParseAdd("application/json");

        request.Headers.UserAgent.ParseAdd(
            "LOCAL-AI-HUB/1.0"
        );

        using var response = await HttpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken
        );

        response.EnsureSuccessStatusCode();

        await using var stream =
            await response.Content.ReadAsStreamAsync(
                cancellationToken
            );

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: cancellationToken
        );

        if (!document.RootElement.TryGetProperty(
                "results",
                out var resultsElement) ||
            resultsElement.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException(
                "La instancia SearXNG no devolvió resultados válidos. " +
                "Verificá que tenga habilitado el formato JSON."
            );
        }

        int maxResults = Math.Clamp(
            searchRequest.MaxResults,
            1,
            20
        );

        var results = new List<SearchResult>();

        foreach (var item in resultsElement.EnumerateArray())
        {
            if (results.Count >= maxResults)
                break;

            string title = GetString(item, "title");
            string url = GetString(item, "url");
            string content = GetString(item, "content");

            if (!Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out var resultUri) ||
                (resultUri.Scheme != Uri.UriSchemeHttps &&
                 resultUri.Scheme != Uri.UriSchemeHttp))
            {
                continue;
            }

            results.Add(new SearchResult
            {
                Title = LimitText(title, 200),
                Url = url,
                Content = LimitText(content, 1500),
                ProviderName = Name,
                Engine = GetEngine(item),
                Category = GetString(item, "category"),
                PublishedDate = GetPublishedDate(item),
                Score = GetScore(item)
            });
        }

        return results;
    }

    private static string GetCategory(SearchIntent intent)
    {
        return intent switch
        {
            SearchIntent.News => "news",

            SearchIntent.TechnicalResearch
                or SearchIntent.Documentation
                or SearchIntent.Troubleshooting
                or SearchIntent.Tutorial
                or SearchIntent.SoftwareDevelopment
                => "it",

            _ => "general"
        };
    }

    private static string GetTimeRange(SearchRecency recency)
    {
        return recency switch
        {
            SearchRecency.Day => "day",
            SearchRecency.Week => "week",
            SearchRecency.Month => "month",
            SearchRecency.Year => "year",
            _ => ""
        };
    }

    private static string GetString(
        JsonElement element,
        string propertyName)
    {
        if (element.TryGetProperty(
                propertyName,
                out var property) &&
            property.ValueKind == JsonValueKind.String)
        {
            return property.GetString() ?? "";
        }

        return "";
    }

    private static string GetEngine(JsonElement item)
    {
        string engine = GetString(item, "engine");

        if (!string.IsNullOrWhiteSpace(engine))
            return engine;

        if (item.TryGetProperty("engines", out var engines) &&
            engines.ValueKind == JsonValueKind.Array)
        {
            return string.Join(
                ", ",
                engines.EnumerateArray()
                    .Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => x.GetString())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
            );
        }

        return "";
    }

    private static DateTimeOffset? GetPublishedDate(
        JsonElement item)
    {
        if (!item.TryGetProperty(
                "publishedDate",
                out var property) ||
            property.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        try
        {
            if (property.ValueKind == JsonValueKind.Number &&
                property.TryGetInt64(out long timestamp))
            {
                return DateTimeOffset.FromUnixTimeSeconds(timestamp);
            }

            if (property.ValueKind == JsonValueKind.String &&
                DateTimeOffset.TryParse(
                    property.GetString(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal,
                    out var date))
            {
                return date;
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }

        return null;
    }

    private static double? GetScore(JsonElement item)
    {
        if (item.TryGetProperty("score", out var property) &&
            property.ValueKind == JsonValueKind.Number &&
            property.TryGetDouble(out double score))
        {
            return score;
        }

        return null;
    }

    private static string LimitText(
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        value = value.Trim();

        return value.Length > maxLength
            ? value[..maxLength] + "..."
            : value;
    }
}
