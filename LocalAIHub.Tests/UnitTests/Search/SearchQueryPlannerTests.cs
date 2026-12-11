
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search;
using Xunit;

namespace LocalAIHub.Tests.Services.Search;

public class SearchQueryPlannerTests
{
    private readonly SearchQueryPlanner _planner = new();

        [Fact]
    public void Plan_NormalSearch_RespectsMaximumOfTwoQueries()
    {
        var request = CreateRequest(
            "Angular 20 documentación",
            SearchIntent.Documentation);

        var result = _planner.Plan(
            request,
            maximumQueries: 100);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Plan_SecurityVerification_ReturnsOnlyOriginalQuery()
    {
        var request = CreateRequest(
            "Vulnerabilidades actuales de .NET",
            SearchIntent.TechnicalResearch);

        var result = _planner.Plan(
            request,
            maximumQueries: 3,
            securityVerification: true);

        Assert.Single(result);
        Assert.Equal(request.Query, result[0].Query);
    }

    [Fact]
    public void Plan_NullRequest_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _planner.Plan(null!));
    }

    [Fact]
    public void Plan_EmptyQuery_ThrowsArgumentException()
    {
        var request = new SearchRequest
        {
            Query = " "
        };

        Assert.Throws<ArgumentException>(
            () => _planner.Plan(request));
    }

    [Fact]
    public void Plan_GeneralIntent_ReturnsOnlyOriginalQuery()
    {
        var request = CreateRequest(
            "¿Cómo funciona un procesador?",
            SearchIntent.General);

        var result = _planner.Plan(request);

        Assert.Single(result);
        Assert.Equal(request.Query, result[0].Query);
    }

    [Fact]
    public void Plan_DocumentationIntent_GeneratesAdditionalQueries()
    {
        var request = CreateRequest(
            "Angular 20 documentación",
            SearchIntent.Documentation);

        var result = _planner.Plan(request);

        Assert.InRange(result.Count, 2, 3);
    }

    [Fact]
    public void Plan_TroubleshootingIntent_GeneratesAdditionalQueries()
    {
        var request = CreateRequest(
            "Error al iniciar ASP.NET Core 10",
            SearchIntent.Troubleshooting);

        var result = _planner.Plan(request);

        Assert.InRange(result.Count, 2, 3);
    }

    [Fact]
    public void Plan_NewsIntent_ReturnsOnlyOriginalQuery()
    {
        var request = CreateRequest(
            "Últimas noticias de tecnología",
            SearchIntent.News);

        var result = _planner.Plan(request);

        Assert.Single(result);
    }

    [Fact]
    public void Plan_DoesNotGenerateDuplicateQueries()
    {
        var request = CreateRequest(
            "Angular 20",
            SearchIntent.Documentation);

        var result = _planner.Plan(request);

        Assert.Equal(
            result.Count,
            result.Select(q => q.Query)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count());
    }

    [Fact]
    public void Plan_PreservesOriginalRequestMetadata()
    {
        var request = CreateRequest(
            "Angular 20 documentación",
            SearchIntent.Documentation);

        request.Language = "es";
        request.MaxResults = 7;
        request.Technology = "Angular";
        request.TechnologyVersion = "20";
        request.PreferredDomains.Add("angular.dev");

        var result = _planner.Plan(request);

        Assert.All(result, planned =>
        {
            Assert.Equal(request.OriginalQuery, planned.OriginalQuery);
            Assert.Equal(request.Intent, planned.Intent);
            Assert.Equal(request.Language, planned.Language);
            Assert.Equal(request.MaxResults, planned.MaxResults);
            Assert.Equal(request.Technology, planned.Technology);
            Assert.Equal(request.TechnologyVersion, planned.TechnologyVersion);
            Assert.Contains("angular.dev", planned.PreferredDomains);
        });
    }

    private static SearchRequest CreateRequest(
        string query,
        SearchIntent intent)
    {
        return new SearchRequest
        {
            Query = query,
            OriginalQuery = query,
            Intent = intent,
            MaxResults = 5
        };
    }
}
