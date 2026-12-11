
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class IntentClassifierTests
{
    private readonly IntentClassifier _classifier = new();

    [Theory]
    [InlineData("ultimas noticias de tecnologia", SearchIntent.News)]
    [InlineData("mejor procesador para gaming", SearchIntent.ProductResearch)]
    [InlineData("comparacion entre angular y react", SearchIntent.Comparison)]
    [InlineData("documentacion oficial de dotnet", SearchIntent.Documentation)]
    [InlineData("como instalar docker", SearchIntent.Tutorial)]
    [InlineData("mi aplicacion no funciona", SearchIntent.Troubleshooting)]
    [InlineData("desarrollar una aplicacion web", SearchIntent.SoftwareDevelopment)]
    [InlineData("historia de internet", SearchIntent.HistoricalResearch)]
    [InlineData("como funciona una cpu", SearchIntent.TechnicalResearch)]
    [InlineData("que es una clase en csharp", SearchIntent.General)]
    public void Classify_ValidQuery_ReturnsExpectedIntent(
        string query,
        SearchIntent expected)
    {
        SearchIntent result = _classifier.Classify(query);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Classify_EmptyQuery_ThrowsArgumentException(
        string query)
    {
        Assert.Throws<ArgumentException>(
            () => _classifier.Classify(query));
    }

    [Fact]
    public void Classify_QuestionAboutErrorDefinition_ReturnsGeneral()
    {
        SearchIntent result = _classifier.Classify(
            "que significa el error 404");

        Assert.Equal(SearchIntent.General, result);
    }

    [Fact]
    public void Classify_TechnicalFailure_ReturnsTroubleshooting()
    {
        SearchIntent result = _classifier.Classify(
            "mi aplicacion angular no funciona");

        Assert.Equal(SearchIntent.Troubleshooting, result);
    }
}
