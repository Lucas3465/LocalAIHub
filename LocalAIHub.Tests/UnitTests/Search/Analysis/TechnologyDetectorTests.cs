
using LocalAIHub.Models.Search;
using LocalAIHub.Services.Search.Analysis;

namespace LocalAIHub.Tests.UnitTests.Search.Analysis;

public class TechnologyDetectorTests
{
    private readonly TechnologyDetector _detector = new();

    [Theory]
    [InlineData("angular 20", "Angular", "20")]
    [InlineData(".net 10.0.4", ".NET", "10.0.4")]
    [InlineData("asp.net core 8.0", "ASP.NET Core", "8.0")]
    [InlineData("c# 12", "C#", "12")]
    [InlineData("c++ 23", "C++", "23")]
    [InlineData("node.js 24.16", "Node.js", "24.16")]
    [InlineData("postgres 17", "PostgreSQL", "17")]
    [InlineData("k8s 1.31", "Kubernetes", "1.31")]
    [InlineData("golang 1.23", "Go", "1.23")]
    [InlineData("javascript", "JavaScript", null)]
    public void Detect_RecognizedTechnology_ReturnsExpectedValues(
        string query,
        string expectedTechnology,
        string? expectedVersion)
    {
        var request = new SearchRequest();

        _detector.Detect(request, query);

        Assert.Equal(expectedTechnology, request.Technology);
        Assert.Equal(expectedVersion, request.TechnologyVersion);
    }

    [Fact]
    public void Detect_UnrecognizedTechnology_DoesNotAssignTechnology()
    {
        var request = new SearchRequest();

        _detector.Detect(request, "una consulta sobre informatica");

        Assert.Null(request.Technology);
        Assert.Null(request.TechnologyVersion);
    }

    [Fact]
    public void Detect_NullRequest_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _detector.Detect(null!, "angular 20"));
    }
}
