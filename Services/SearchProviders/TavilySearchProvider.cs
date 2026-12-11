
using LocalAIHub.Models.Search;
using LocalAIHub.Services;

namespace LocalAIHub.Services.SearchProviders;

public class TavilySearchProvider : ISearchProvider
{
    private readonly WebSearchService _webSearchService;

    public string Name => "Tavily";

    public TavilySearchProvider(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException(
                "La API Key de Tavily no puede estar vacía."
            );
        }

        _webSearchService = new WebSearchService(apiKey);
    }

    // Método anterior: mantiene compatibilidad.
    public Task<List<WebSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        return _webSearchService.SearchAsync(
            query,
            cancellationToken
        );
    }

    // Nuevo método: utiliza el modelo común.
    public async Task<List<SearchResult>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var results = await _webSearchService.SearchAsync(
            request,
            cancellationToken
        );

        return results.Select(result => new SearchResult
        {
            Title = result.Title,
            Url = result.Url,
            Content = result.Content,
            ProviderName = Name
        }).ToList();
    }
}
