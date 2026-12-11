
using LocalAIHub.Models.Search;

namespace LocalAIHub.Services.SearchProviders;

public interface ISearchProvider
{
    string Name { get; }

    Task<List<SearchResult>> SearchAsync(
        SearchRequest request,
        CancellationToken cancellationToken = default
    );
}
