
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
                "La API Key de Tavily no puede estar vacía.",
                nameof(apiKey));
        }

        _webSearchService = new WebSearchService(apiKey);
    }

    public async Task<List<SearchResult>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var results = await _webSearchService.SearchAsync(
            request,
            cancellationToken);

        return results.Select(result => new SearchResult
        {
            Title = result.Title,
            Url = result.Url,
            Content = result.Content,
            ProviderName = Name
        }).ToList();
    }
}
