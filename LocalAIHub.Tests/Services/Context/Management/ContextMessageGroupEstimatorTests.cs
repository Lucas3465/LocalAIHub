
using LocalAIHub;
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Estimation;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextMessageGroupEstimatorTests
{
    private readonly ContextMessageGroupEstimator _estimator;

    public ContextMessageGroupEstimatorTests()
    {
        var heuristicEstimator = new HeuristicTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            new ITokenEstimator[] { heuristicEstimator });

        var estimationService = new TokenEstimationService(registry);

        var messageTokenEstimator =
            new ContextMessageTokenEstimator(estimationService);

        _estimator = new ContextMessageGroupEstimator(
            messageTokenEstimator);
    }

    [Fact]
    public void EstimateGroups_WhenGroupsContainMessages_EstimatesEachGroup()
    {
        var groups = new[]
        {
            new ContextMessageGroup
            {
                Messages = new[]
                {
                    new OllamaChatMessage
                    {
                        Role = "user",
                        Content = "Hello"
                    }
                }
            },
            new ContextMessageGroup
            {
                Messages = new[]
                {
                    new OllamaChatMessage
                    {
                        Role = "assistant",
                        Content = "Hello, how can I help?"
                    }
                }
            }
        };

        var result = _estimator.EstimateGroups(
            groups,
            "qwen2.5-coder:14b");

        Assert.Equal(2, result.Count);
        Assert.All(result, group => Assert.True(group.EstimatedTokens > 0));
    }

    [Fact]
    public void EstimateGroups_PreservesMessagesAndProtectionStatus()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Test message"
            }
        };

        var groups = new[]
        {
            new ContextMessageGroup
            {
                Messages = messages,
                IsProtected = true
            }
        };

        var result = _estimator.EstimateGroups(
            groups,
            "qwen2.5-coder:14b");

        Assert.Same(messages, result[0].Messages);
        Assert.True(result[0].IsProtected);
    }

    [Fact]
    public void CalculateTotalTokens_WhenGroupsContainEstimates_ReturnsSum()
    {
        var groups = new[]
        {
            new ContextMessageGroup { EstimatedTokens = 100 },
            new ContextMessageGroup { EstimatedTokens = 200 },
            new ContextMessageGroup { EstimatedTokens = 50 }
        };

        var result = _estimator.CalculateTotalTokens(groups);

        Assert.Equal(350L, result);
    }

    [Fact]
    public void CalculateTotalTokens_WhenGroupsAreEmpty_ReturnsZero()
    {
        var result = _estimator.CalculateTotalTokens(
            Array.Empty<ContextMessageGroup>());

        Assert.Equal(0L, result);
    }

    [Fact]
    public void CalculateTotalTokens_WhenEstimateIsNegative_ThrowsArgumentException()
    {
        var groups = new[]
        {
            new ContextMessageGroup { EstimatedTokens = -1 }
        };

        Assert.Throws<ArgumentException>(
            () => _estimator.CalculateTotalTokens(groups));
    }

    [Fact]
    public void EstimateGroups_WhenGroupsAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _estimator.EstimateGroups(
                null!,
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void EstimateGroups_WhenModelNameIsEmpty_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => _estimator.EstimateGroups(
                Array.Empty<ContextMessageGroup>(),
                ""));
    }

    [Fact]
    public void EstimateGroups_WhenGroupIsNull_ThrowsArgumentNullException()
    {
        var groups = new ContextMessageGroup[] { null! };

        Assert.Throws<ArgumentNullException>(
            () => _estimator.EstimateGroups(
                groups,
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void CalculateTotalTokens_WhenGroupIsNull_ThrowsArgumentNullException()
    {
        var groups = new ContextMessageGroup[] { null! };

        Assert.Throws<ArgumentNullException>(
            () => _estimator.CalculateTotalTokens(groups));
    }
}
