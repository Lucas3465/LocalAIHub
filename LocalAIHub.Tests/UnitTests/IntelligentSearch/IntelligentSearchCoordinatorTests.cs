
using LocalAIHub.Models.Search;
using LocalAIHub.Services.IntelligentSearch;
using LocalAIHub.Services.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.IntelligentSearch;

public class IntelligentSearchCoordinatorTests
{
    private readonly IntelligentSearchCoordinator _coordinator;

    public IntelligentSearchCoordinatorTests()
    {
        var contextAnalyzer = new SearchContextAnalyzer(
            new QueryNormalizer(),
            new IntentClassifier(),
            new TechnologyDetector(),
            new RecencyAnalyzer(),
            new SecurityQueryDetector());

        var builder = new SearchPlanBuilder(contextAnalyzer);
        var validator = new SearchPlanValidator();

        var planningService = new SearchPlanningService(
            builder,
            validator);

        var searchPolicyService = new SearchPolicyService(
            new QueryNormalizer(),
            new SecurityQueryDetector());

        _coordinator = new IntelligentSearchCoordinator(
            planningService,
            searchPolicyService);
    }

    [Fact]
    public void Prepare_NormalRequest_ReturnsLocalOnly()
    {
        var context = new SearchContext
        {
            UserRequest = "Explicame qué es una clase en C#",
            HasSearchProvider = false,
            WebSearchEnabled = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.True(result.Success);
        Assert.NotNull(result.Plan);
        Assert.NotNull(result.Decision);
        Assert.False(result.Decision.AllowWebSearch);
        Assert.Equal(SearchExecutionStatus.LocalOnly, result.Status);
    }

    [Fact]
    public void Prepare_SecurityRequestWithProvider_AllowsWebSearch()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.True(result.Success);
        Assert.True(result.Decision!.AllowWebSearch);
        Assert.Equal(SearchExecutionStatus.NotStarted, result.Status);
    }

    [Fact]
    public void Prepare_SecurityRequestWithoutProvider_ReportsMissingVerification()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = false,
            WebSearchEnabled = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.False(result.Decision!.AllowWebSearch);
        Assert.True(result.Decision.RequiresUserNotice);
        Assert.False(result.Decision.CanProceedOffline);
    }

    [Fact]
    public void Prepare_WebSearchDisabled_ReturnsCorrectStatus()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = true,
            WebSearchEnabled = false
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.Equal(SearchExecutionStatus.WebSearchDisabled, result.Status);
        Assert.False(result.Decision!.AllowWebSearch);
        Assert.True(result.Decision.RequiresUserNotice);
    }

    [Fact]
    public void Prepare_StrictOffline_ReturnsOfflineStatus()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = true,
            WebSearchEnabled = true,
            StrictOfflineMode = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.Equal(SearchExecutionStatus.Offline, result.Status);
        Assert.False(result.Decision!.AllowWebSearch);
        Assert.True(result.Decision.RequiresUserNotice);
    }

    [Fact]
    public void Prepare_ProviderUnavailable_ReturnsCorrectStatus()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = false,
            WebSearchEnabled = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.Equal(SearchExecutionStatus.ProviderUnavailable, result.Status);
        Assert.False(result.Decision!.AllowWebSearch);
        Assert.True(result.Decision.RequiresUserNotice);
        Assert.NotEmpty(result.Warnings);
    }
        [Fact]
    public void Prepare_SecurityRequestWithProvider_CreatesAuthorizedExecution()
    {
        var context = new SearchContext
        {
            UserRequest = "Buscar vulnerabilidades actuales de .NET",
            HasSearchProvider = true,
            WebSearchEnabled = true
        };

        SearchExecutionResult result = _coordinator.Prepare(context);

        Assert.True(result.Decision!.AllowWebSearch);
        Assert.NotNull(result.Authorization);
        Assert.InRange(
            result.Authorization!.MaximumQueries,
            1,
            3);
    }
}
