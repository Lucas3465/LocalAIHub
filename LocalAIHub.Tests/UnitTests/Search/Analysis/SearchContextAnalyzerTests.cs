
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class SearchContextAnalyzerTests
{
    private readonly SearchContextAnalyzer _analyzer = new(
        new QueryNormalizer(),
        new IntentClassifier(),
        new TechnologyDetector(),
        new RecencyAnalyzer(),
        new SecurityQueryDetector());

    [Fact]
    public void Analyze_CompleteSecurityQuery_ExtractsAllExpectedInformation()
    {
        const string query =
            "Buscá vulnerabilidades recientes de Angular 20";

        SearchContextAnalysis result = _analyzer.Analyze(query);

        Assert.Equal(query, result.OriginalRequest);
        Assert.Equal(
            "busca vulnerabilidades recientes de angular 20",
            result.NormalizedQuery);

        Assert.Equal(SearchIntent.TechnicalResearch, result.SearchRequest.Intent);
        Assert.Equal("Angular", result.SearchRequest.Technology);
        Assert.Equal("20", result.SearchRequest.TechnologyVersion);
        Assert.Equal(SearchRecency.Week, result.SearchRequest.Recency);
        Assert.True(result.RequiresSecurityVerification);
    }

    [Fact]
    public void Analyze_GeneralProgrammingQuery_DoesNotRequireSecurityVerification()
    {
        SearchContextAnalysis result = _analyzer.Analyze(
            "¿Cómo crear una API en ASP.NET Core 8?");

        Assert.Equal("ASP.NET Core", result.SearchRequest.Technology);
        Assert.Equal("8", result.SearchRequest.TechnologyVersion);
        Assert.False(result.RequiresSecurityVerification);
    }

    [Fact]
    public void Analyze_NewsQuery_DetectsNewsIntentAndRecency()
    {
        SearchContextAnalysis result = _analyzer.Analyze(
            "Últimas noticias de tecnología hoy");

        Assert.Equal(SearchIntent.News, result.SearchRequest.Intent);
        Assert.Equal(SearchRecency.Day, result.SearchRequest.Recency);
    }

    [Fact]
    public void Analyze_DocumentationQuery_DetectsTechnologyWithoutFalseSecurityFlag()
    {
        SearchContextAnalysis result = _analyzer.Analyze(
            "Documentación de C# 12");

        Assert.Equal(SearchIntent.Documentation, result.SearchRequest.Intent);
        Assert.Equal("C#", result.SearchRequest.Technology);
        Assert.Equal("12", result.SearchRequest.TechnologyVersion);
        Assert.False(result.RequiresSecurityVerification);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public void Analyze_EmptyQuery_ThrowsArgumentException(string query)
    {
        Assert.Throws<ArgumentException>(
            () => _analyzer.Analyze(query));
    }
}
