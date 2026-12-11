
using LocalAIHub.Models.Search;
using LocalAIHub.Services;
using LocalAIHub.Services.Search;
using LocalAIHub.Services.SearchProviders;
using Xunit;

namespace LocalAIHub.Tests.Services.Search;

public class SearchEngineTests
{

        [Fact]
    public void AuthorizedSearchExecution_ClampsNormalBudgetToTwo()
    {
        var plan = CreatePlan(
            SearchIntent.Documentation,
            maximumQueries: 100);

        var authorization = new AuthorizedSearchExecution(plan, 100);

        Assert.Equal(2, authorization.MaximumQueries);
    }

    [Fact]
    public void AuthorizedSearchExecution_ClampsSecurityBudgetToThree()
    {
        var plan = CreatePlan(
            SearchIntent.TechnicalResearch,
            maximumQueries: 100,
            securityVerification: true);

        var authorization = new AuthorizedSearchExecution(plan, 100);

        Assert.Equal(3, authorization.MaximumQueries);
    }


[Fact]
public async Task SearchAsync_MultipleSecurityRequests_SharesThreeQueryBudget()
{
    var provider = new FakeSearchProvider();
    var engine = CreateEngine(provider);

    var plan = CreatePlan(
        SearchIntent.TechnicalResearch,
        maximumQueries: 5,
        securityVerification: true);

    plan.Queries.Add(new SearchRequest
    {
        Query = "CVE actuales de .NET",
        OriginalQuery = "CVE actuales de .NET",
        Intent = SearchIntent.TechnicalResearch,
        MaxResults = 5
    });

    plan.Queries.Add(new SearchRequest
    {
        Query = "Avisos de seguridad de .NET",
        OriginalQuery = "Avisos de seguridad de .NET",
        Intent = SearchIntent.TechnicalResearch,
        MaxResults = 5
    });

    plan.Queries.Add(new SearchRequest
    {
        Query = "Exploits de .NET",
        OriginalQuery = "Exploits de .NET",
        Intent = SearchIntent.TechnicalResearch,
        MaxResults = 5
    });

    var authorization = new AuthorizedSearchExecution(plan, 5);

    await engine.SearchAsync(authorization);

    Assert.Equal(3, provider.ExecutedQueries.Count);
}




[Fact]
public async Task SearchAsync_Authorization_UsesImmutablePlanSnapshot()
{
    var provider = new FakeSearchProvider();
    var engine = CreateEngine(provider);

    var plan = CreatePlan(
        SearchIntent.Documentation,
        maximumQueries: 2);

    var authorization = new AuthorizedSearchExecution(plan, 2);

    // Modificar el plan original después de autorizarlo.
    plan.RequiresWebSearch = false;
    plan.MaximumSearchQueries = 0;
    plan.Queries[0].Query = "Consulta modificada";
    plan.Queries.Clear();

    var results = await engine.SearchAsync(authorization);

    Assert.NotEmpty(results);

    // Puede ejecutar una consulta adicional generada
    // por SearchQueryPlanner.
    Assert.InRange(provider.ExecutedQueries.Count, 1, 2);

    // La consulta original debe conservarse.
    Assert.Equal(
        "Angular 20 documentación",
        provider.ExecutedQueries[0]);

    // La modificación posterior no debe afectar la autorización.
    Assert.DoesNotContain(
        "Consulta modificada",
        provider.ExecutedQueries);
}


    [Fact]
    public async Task SearchAsync_Authorization_RespectsAuthorizedQueryBudget()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var authorization = CreateAuthorization(
            SearchIntent.Documentation,
            maximumQueries: 1);

        var results = await engine.SearchAsync(authorization);

        Assert.Single(provider.ExecutedQueries);
        Assert.NotEmpty(results);
    }

    [Fact]
    public async Task SearchAsync_MultipleRequests_DoesNotExceedTwoQueries()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var plan = CreatePlan(
            SearchIntent.Documentation,
            maximumQueries: 5);

        plan.Queries.Add(new SearchRequest
        {
            Query = "ASP.NET Core documentation",
            OriginalQuery = "ASP.NET Core documentation",
            Intent = SearchIntent.Documentation,
            Technology = "ASP.NET Core",
            MaxResults = 5
        });

        plan.Queries.Add(new SearchRequest
        {
            Query = "Entity Framework Core documentation",
            OriginalQuery = "Entity Framework Core documentation",
            Intent = SearchIntent.Documentation,
            Technology = "Entity Framework Core",
            MaxResults = 5
        });

        var authorization = new AuthorizedSearchExecution(plan, 5);

        await engine.SearchAsync(authorization);

        Assert.Collection(
            provider.ExecutedQueries,
            _ => { },
            _ => { });
    }

    [Fact]
    public async Task SearchAsync_NormalSearch_DoesNotExceedTwoQueries()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var authorization = CreateAuthorization(
            SearchIntent.Documentation,
            maximumQueries: 5);

        await engine.SearchAsync(authorization);

        Assert.InRange(provider.ExecutedQueries.Count, 1, 2);
    }

    [Fact]
    public async Task SearchAsync_SecuritySearch_DoesNotExceedThreeQueries()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var authorization = CreateAuthorization(
            SearchIntent.TechnicalResearch,
            maximumQueries: 5,
            securityVerification: true);

        await engine.SearchAsync(authorization);

        Assert.InRange(provider.ExecutedQueries.Count, 1, 3);
    }

    [Fact]
    public void AuthorizedSearchExecution_RejectsZeroBudget()
    {
        var plan = CreatePlan(
            SearchIntent.Documentation,
            maximumQueries: 5);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new AuthorizedSearchExecution(plan, 0));
    }

    [Fact]
    public async Task SearchAsync_RejectsPlanWithoutWebSearch()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var plan = CreatePlan(
            SearchIntent.General,
            maximumQueries: 2);

        plan.RequiresWebSearch = false;

        var authorization = new AuthorizedSearchExecution(plan, 2);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => engine.SearchAsync(authorization));

        Assert.Empty(provider.ExecutedQueries);
    }

    [Fact]
    public async Task SearchAsync_PropagatesCancellation()
    {
        var provider = new FakeSearchProvider();
        var engine = CreateEngine(provider);

        var authorization = CreateAuthorization(
            SearchIntent.Documentation,
            maximumQueries: 2);

        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => engine.SearchAsync(
                authorization,
                cancellation.Token));

        Assert.Empty(provider.ExecutedQueries);
    }

    private static SearchEngine CreateEngine(
        FakeSearchProvider provider)
    {
        return new SearchEngine(
            provider,
            new SearchQueryPlanner(),
            new SearchResultProcessor());
    }

    private static AuthorizedSearchExecution CreateAuthorization(
        SearchIntent intent,
        int maximumQueries,
        bool securityVerification = false)
    {
        var plan = CreatePlan(
            intent,
            maximumQueries,
            securityVerification);

        return new AuthorizedSearchExecution(
            plan,
            maximumQueries);
    }

    private static SearchPlan CreatePlan(
        SearchIntent intent,
        int maximumQueries,
        bool securityVerification = false)
    {
        var request = new SearchRequest
        {
            Query = "Angular 20 documentación",
            OriginalQuery = "Angular 20 documentación",
            Intent = intent,
            Technology = "Angular",
            TechnologyVersion = "20",
            MaxResults = 5
        };

        return new SearchPlan
        {
            OriginalRequest = request.OriginalQuery,
            Objective = intent.ToString(),
            Intent = intent,
            RequiresWebSearch = true,
            RequiresSecurityVerification = securityVerification,
            MaximumSearchQueries = maximumQueries,
            Queries = new List<SearchRequest> { request }
        };
    }

    private sealed class FakeSearchProvider : ISearchProvider
    {
        public string Name => "FakeProvider";

        public List<string> ExecutedQueries { get; } = new();

        public Task<List<SearchResult>> SearchAsync(
            SearchRequest request,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ExecutedQueries.Add(request.Query);

            var results = new List<SearchResult>
            {
                new()
                {
                    Title = "Angular 20 Documentation",
                    Url = "https://angular.dev/overview",
                    Content = "Official Angular 20 documentation.",
                    ProviderName = Name
                }
            };

            return Task.FromResult(results);
        }
    }
}
