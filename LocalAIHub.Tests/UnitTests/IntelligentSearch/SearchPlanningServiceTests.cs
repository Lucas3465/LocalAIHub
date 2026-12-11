using LocalAIHub.Models.Search;
using LocalAIHub.Services.IntelligentSearch;
using LocalAIHub.Services.Search;
using LocalAIHub.Services.Search.Analysis;
namespace LocalAIHub.Tests.UnitTests.IntelligentSearch;

public class SearchPlanningServiceTests
{
    private readonly SearchPlanningService _planningService;

    public SearchPlanningServiceTests()
    {
        var contextAnalyzer = new SearchContextAnalyzer(
        new QueryNormalizer(),
        new IntentClassifier(),
        new TechnologyDetector(),
        new RecencyAnalyzer(),
        new SecurityQueryDetector());

        var builder = new SearchPlanBuilder(contextAnalyzer);
        var validator = new SearchPlanValidator();

        _planningService = new SearchPlanningService(builder, validator);
    }

    [Fact]
    public void CreatePlan_NormalRequest_CreatesValidPlan()
    {
        SearchPlan plan = _planningService.CreatePlan(
            "Explicame qué es una clase en C#");

        Assert.NotNull(plan);
        Assert.False(string.IsNullOrWhiteSpace(plan.OriginalRequest));
        Assert.NotEmpty(plan.Queries);
    }

    [Fact]
    public void CreatePlan_EmptyRequest_ThrowsException()
    {
        Assert.Throws<ArgumentException>(
            () => _planningService.CreatePlan(" "));
    }

    [Fact]
    public void CreatePlan_SecurityRequest_RequiresWebVerification()
    {
        SearchPlan plan = _planningService.CreatePlan(
            "Buscar vulnerabilidades actuales de .NET");

        Assert.True(plan.RequiresSecurityVerification);
        Assert.True(plan.RequiresCurrentInformation);
        Assert.True(plan.RequiresWebSearch);
        Assert.InRange(plan.MaximumSearchQueries, 1, 3);
    }
}