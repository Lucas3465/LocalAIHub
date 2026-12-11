
using System.Text.Json;
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Estimation;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextMessageTokenEstimatorTests
{
    private readonly ContextMessageTokenEstimator _estimator;

    public ContextMessageTokenEstimatorTests()
    {
        var heuristicEstimator = new HeuristicTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            new ITokenEstimator[] { heuristicEstimator });

        var estimationService = new TokenEstimationService(registry);

        _estimator = new ContextMessageTokenEstimator(estimationService);
    }

    [Fact]
    public void Estimate_WhenGroupContainsText_ReturnsTokenEstimate()
    {
        var group = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "user",
                    Content = "Hello, how are you?"
                }
            }
        };

        var result = _estimator.Estimate(group, "qwen2.5-coder:14b");

        Assert.True(result.TokenCount > 0);
        Assert.False(result.IsExact);
        Assert.Equal("Heuristic", result.EstimatorName);
    }

    [Fact]
    public void Estimate_WhenGroupContainsToolName_IncludesItInEstimate()
    {
        var withoutTool = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "tool",
                    Content = "Result"
                }
            }
        };

        var withTool = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "tool",
                    ToolName = "web_search",
                    Content = "Result"
                }
            }
        };

        var first = _estimator.Estimate(
            withoutTool,
            "qwen2.5-coder:14b");

        var second = _estimator.Estimate(
            withTool,
            "qwen2.5-coder:14b");

        Assert.True(second.TokenCount > first.TokenCount);
    }

    [Fact]
    public void Estimate_WhenGroupContainsToolCalls_IncludesArguments()
    {
        var group = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "assistant",
                    ToolCalls = new List<OllamaToolCall>
                    {
                        new()
                        {
                            Function = new OllamaToolCallFunction
                            {
                                Name = "web_search",
                                Arguments = JsonDocument.Parse(
                                    """{"query":"latest technology news"}""")
                                    .RootElement.Clone()
                            }
                        }
                    }
                }
            }
        };

        var result = _estimator.Estimate(
            group,
            "qwen2.5-coder:14b");

        Assert.True(result.TokenCount > 0);
    }

    [Fact]
    public void Estimate_WhenGroupContainsImages_AddsWarning()
    {
        var group = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "user",
                    Content = "Describe this image",
                    Images = new List<string> { "base64-image-data" }
                }
            }
        };

        var result = _estimator.Estimate(
            group,
            "qwen2.5-coder:14b");

        Assert.False(result.IsExact);
        Assert.Contains("Image payloads", result.Notes);
    }

    [Fact]
    public void Estimate_WhenGroupIsEmpty_ReturnsZeroTokens()
    {
        var group = new ContextMessageGroup();

        var result = _estimator.Estimate(
            group,
            "qwen2.5-coder:14b");

        Assert.Equal(0, result.TokenCount);
    }

    [Fact]
    public void Estimate_WhenGroupIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _estimator.Estimate(
                null!,
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void Estimate_WhenModelNameIsEmpty_ThrowsArgumentException()
    {
        var group = new ContextMessageGroup();

        Assert.Throws<ArgumentException>(
            () => _estimator.Estimate(group, ""));
    }
}
