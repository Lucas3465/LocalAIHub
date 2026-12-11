
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services;

public class WebSearchService
{
    private readonly HttpClient _httpClient = new();
    private readonly string _apiKey;

    public WebSearchService(string apiKey)
    {
        _apiKey = apiKey;

        _httpClient.BaseAddress = new Uri("https://api.tavily.com/");
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    // Método anterior: mantiene compatibilidad.
    public Task<List<WebSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        return SearchAsync(
            new SearchRequest
            {
                Query = query
            },
            cancellationToken
        );
    }

    // Nuevo método: búsqueda con parámetros inteligentes.
    public async Task<List<WebSearchResult>> SearchAsync(
        SearchRequest searchRequest,
        CancellationToken cancellationToken = default)
    {
        if (searchRequest == null)
            throw new ArgumentNullException(nameof(searchRequest));

        if (string.IsNullOrWhiteSpace(searchRequest.Query))
            throw new ArgumentException(
                "La búsqueda no puede estar vacía."
            );

        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException(
                "No se configuró la API Key de Tavily."
            );

        string topic = searchRequest.Intent == SearchIntent.News
            ? "news"
            : "general";

        string searchDepth = searchRequest.Intent switch
        {
            SearchIntent.TechnicalResearch
                or SearchIntent.Documentation
                or SearchIntent.Troubleshooting
                or SearchIntent.Tutorial
                or SearchIntent.Comparison
                or SearchIntent.SoftwareDevelopment
                => "advanced",

            _ => "basic"
        };

        var payload = new Dictionary<string, object>
        {
            ["query"] = searchRequest.Query.Trim(),
            ["topic"] = topic,
            ["search_depth"] = searchDepth,
            ["max_results"] = Math.Clamp(
                searchRequest.MaxResults,
                1,
                20
            ),
            ["include_answer"] = false
        };

        if (searchRequest.Recency != SearchRecency.Any)
        {
            string timeRange = searchRequest.Recency switch
            {
                SearchRecency.Day => "day",
                SearchRecency.Week => "week",
                SearchRecency.Month => "month",
                SearchRecency.Year => "year",
                _ => ""
            };

            if (!string.IsNullOrEmpty(timeRange))
                payload["time_range"] = timeRange;
        }

        if (searchRequest.PreferredDomains.Count > 0)
        {
            payload["include_domains"] =
                searchRequest.PreferredDomains;
        }

        if (searchRequest.ExcludedDomains.Count > 0)
        {
            payload["exclude_domains"] =
                searchRequest.ExcludedDomains;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "search"
        );

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _apiKey);

        request.Content = JsonContent.Create(payload);

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken
        );

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<TavilySearchResponse>(
                cancellationToken: cancellationToken
            );

        return result?.Results ?? new List<WebSearchResult>();
    }
}

public class TavilySearchResponse
{
    [JsonPropertyName("results")]
    public List<WebSearchResult> Results { get; set; } = new();
}

public class WebSearchResult
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";
}
