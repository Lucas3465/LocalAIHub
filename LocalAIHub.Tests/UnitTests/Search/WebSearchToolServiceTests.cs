
using LocalAIHub.Models.Search;
using LocalAIHub.Services;
using LocalAIHub.Services.Search;
using Xunit;
using LocalAIHub.Services.SearchProviders;

namespace LocalAIHub.Tests.Services.Search;

public class WebSearchToolServiceTests
{
    [Fact]
    public async Task ExecuteAuthorizedAsync_NullAuthorization_ThrowsException()
    {
        var engine = new SearchEngine(
            new FakeSearchProvider(),
            new SearchQueryPlanner(),
            new SearchResultProcessor());

        var service = new WebSearchToolService(engine);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => service.ExecuteAuthorizedAsync(null!));
    }

    [Fact]
    public async Task ExecuteAuthorizedAsync_CancelledToken_ThrowsOperationCanceledException()
    {
        var engine = new SearchEngine(
            new FakeSearchProvider(),
            new SearchQueryPlanner(),
            new SearchResultProcessor());

        var service = new WebSearchToolService(engine);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var plan = new SearchPlan
        {
            OriginalRequest = "Buscar documentación",
            RequiresWebSearch = true,
            MaximumSearchQueries = 1
        };

        var authorization =
            new AuthorizedSearchExecution(plan, 1);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.ExecuteAuthorizedAsync(
                authorization,
                cancellation.Token));
    }

    [Fact]
    public async Task ExecuteAuthorizedAsync_LimitsResultsToFive()
    {
        var engine = new SearchEngine(
            new FakeSearchProvider(),
            new SearchQueryPlanner(),
            new SearchResultProcessor());

        var service = new WebSearchToolService(engine);

        var plan = new SearchPlan
{
    OriginalRequest = "Buscar información general",
    RequiresWebSearch = true,
    MaximumSearchQueries = 1,
    Queries =
    [
        new SearchRequest
        {
            Query = "Buscar información general",
            OriginalQuery = "Buscar información general",
            MaxResults = 10
        }
    ]
};

        var authorization =
            new AuthorizedSearchExecution(plan, 1);

        string json = await service.ExecuteAuthorizedAsync(authorization);

        using var document = System.Text.Json.JsonDocument.Parse(json);

        var results = document.RootElement.GetProperty("results");

        Assert.Equal(5, results.GetArrayLength());
    }

    [Fact]
    public async Task ExecuteAuthorizedAsync_LimitsFieldLengths()
    {
        var engine = new SearchEngine(
            new FakeSearchProvider(longResults: true),
            new SearchQueryPlanner(),
            new SearchResultProcessor());

        var service = new WebSearchToolService(engine);

        var plan = new SearchPlan
{
    OriginalRequest = "Buscar información general",
    RequiresWebSearch = true,
    MaximumSearchQueries = 1,
    Queries =
    [
        new SearchRequest
        {
            Query = "Buscar información general",
            OriginalQuery = "Buscar información general",
            MaxResults = 10
        }
    ]
};
        var authorization =
            new AuthorizedSearchExecution(plan, 1);

        string json = await service.ExecuteAuthorizedAsync(authorization);

        using var document = System.Text.Json.JsonDocument.Parse(json);

        var result = document.RootElement
            .GetProperty("results")[0];

        Assert.True(result.GetProperty("title").GetString()!.Length <= 203);
        Assert.True(result.GetProperty("url").GetString()!.Length <= 1003);
        Assert.True(result.GetProperty("content").GetString()!.Length <= 1503);
    }

    [Fact]
    public async Task ExecuteAuthorizedAsync_IncludesOriginalQueryAndWarning()
    {
        const string originalQuery = "Buscar documentación de .NET";

        var engine = new SearchEngine(
            new FakeSearchProvider(),
            new SearchQueryPlanner(),
            new SearchResultProcessor());

        var service = new WebSearchToolService(engine);

        var plan = new SearchPlan
        {
            OriginalRequest = originalQuery,
            RequiresWebSearch = true,
            MaximumSearchQueries = 1
        };

        var authorization =
            new AuthorizedSearchExecution(plan, 1);

        string json = await service.ExecuteAuthorizedAsync(authorization);

        using var document = System.Text.Json.JsonDocument.Parse(json);

        var root = document.RootElement;

        Assert.Equal(
            originalQuery,
            root.GetProperty("query").GetString());

        Assert.Contains(
            "contenido externo no confiable",
            root.GetProperty("warning").GetString());
    }

    private sealed class FakeSearchProvider : ISearchProvider
    {

        private readonly bool _longResults;

        public FakeSearchProvider(bool longResults = false)
            {
                _longResults = longResults;
            }
        public string Name => "FakeProvider";

        public Task<List<SearchResult>> SearchAsync(
            SearchRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var results = Enumerable.Range(1, 10)
                .Select(i => new SearchResult
{
    Title = _longResults
        ? $"Resultado {i} " + new string('T', 250)
        : $"Resultado {i}",

    Url = _longResults
        ? $"https://example.com/{new string('a', 1100)}/{i}"
        : $"https://example.com/{i}",

    Content = _longResults
        ? new string('C', 2000)
        : $"Contenido de prueba {i}",

    ProviderName = Name
})
                .ToList();

            return Task.FromResult(results);
        }
    }
}
