
using LocalAIHub.Models.Search;
using LocalAIHub.Services;

namespace LocalAIHub.Services.SearchProviders;

public interface ISearchProvider
{
    string Name { get; }

    // Método anterior: se mantiene para compatibilidad.
    Task<List<WebSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default
    );

    // Nuevo método: recibe solicitudes estructuradas.
    async Task<List<SearchResult>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Query))
            throw new ArgumentException(
                "La consulta no puede estar vacía."
            );

        var results = await SearchAsync(
            request.Query,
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
