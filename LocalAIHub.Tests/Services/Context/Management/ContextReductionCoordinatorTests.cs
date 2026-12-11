
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Estimation;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextReductionCoordinatorTests
{

    
[Fact]
public void Process_WhenContextFitsBudget_ReturnsEstimatedGroups()
{
    var messages = new[]
    {
        new OllamaChatMessage
        {
            Role = "user",
            Content = "Hello"
        }
    };

    var result = _coordinator.Process(
        messages,
        CreateBudget(1000),
        CreateOptions(),
        "qwen2.5-coder:14b");

    Assert.False(result.WasReduced);
    Assert.Single(result.RemainingGroups);
    Assert.True(result.RemainingGroups[0].EstimatedTokens > 0);
    Assert.Equal(
        ContextReductionStrategy.None,
        result.Strategy);
}

    private readonly ContextReductionCoordinator _coordinator;

    public ContextReductionCoordinatorTests()
    {
        var heuristicEstimator = new HeuristicTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            new ITokenEstimator[] { heuristicEstimator });

        var estimationService = new TokenEstimationService(registry);

        var messageTokenEstimator =
            new ContextMessageTokenEstimator(estimationService);

        var groupEstimator = new ContextMessageGroupEstimator(
            messageTokenEstimator);

        _coordinator = new ContextReductionCoordinator(
            new ContextMessageGrouper(),
            groupEstimator,
            new ContextBudgetEvaluator(),
            new ContextReductionEngine());
    }

    [Fact]
    public void Process_WhenContextFitsBudget_DoesNotReduce()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Hello"
            }
        };

        var result = _coordinator.Process(
            messages,
            CreateBudget(1000),
            CreateOptions(),
            "qwen2.5-coder:14b");

        Assert.False(result.WasReduced);
        Assert.Single(result.RemainingGroups);
        Assert.Equal(0, result.MessagesRemoved);
    }

    [Fact]
    public void Process_WhenContextExceedsBudget_ReducesOldMessages()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = string.Join(" ", Enumerable.Repeat("message", 2000))
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = string.Join(" ", Enumerable.Repeat("message", 2000))
            }
        };

        var result = _coordinator.Process(
            messages,
            CreateBudget(100),
            CreateOptions(),
            "qwen2.5-coder:14b");

        Assert.True(result.WasReduced);
        Assert.True(result.MessagesRemoved > 0);
        Assert.True(result.FinalTokenCount <= result.OriginalTokenCount);
    }

    [Fact]
    public void Process_PreservesOriginalConversation()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "First message"
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Second message"
            }
        };

        _coordinator.Process(
            messages,
            CreateBudget(1000),
            CreateOptions(),
            "qwen2.5-coder:14b");

        Assert.Equal(2, messages.Length);
        Assert.Equal("First message", messages[0].Content);
        Assert.Equal("Second message", messages[1].Content);
    }

    [Fact]
    public void Process_PreservesLastAssistantMessage()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = new string('A', 2000)
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Recent response"
            }
        };

        var result = _coordinator.Process(
            messages,
            CreateBudget(100),
            CreateOptions(),
            "qwen2.5-coder:14b");

        Assert.Contains(
            result.RemainingGroups.SelectMany(group => group.Messages),
            message => message.Role == "assistant" &&
                       message.Content == "Recent response");
    }

    [Fact]
    public void Process_WhenMessagesAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _coordinator.Process(
                null!,
                CreateBudget(1000),
                CreateOptions(),
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void Process_WhenBudgetIsInvalid_ThrowsArgumentException()
    {
        var invalidBudget = new ContextBudget
        {
            TotalTokens = 100,
            ReservedOutputTokens = 100,
            SafetyMarginTokens = 10
        };

        Assert.Throws<ArgumentException>(
            () => _coordinator.Process(
                Array.Empty<OllamaChatMessage>(),
                invalidBudget,
                CreateOptions(),
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void Process_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _coordinator.Process(
                Array.Empty<OllamaChatMessage>(),
                CreateBudget(1000),
                null!,
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void Process_WhenModelNameIsEmpty_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => _coordinator.Process(
                Array.Empty<OllamaChatMessage>(),
                CreateBudget(1000),
                CreateOptions(),
                ""));
    }

    private static ContextBudget CreateBudget(int totalTokens)
    {
        return new ContextBudget
        {
            TotalTokens = totalTokens,
            ReservedOutputTokens = 20,
            SafetyMarginTokens = 10
        };
    }

    private static ContextReductionOptions CreateOptions()
    {
        return new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            MinimumRecentMessagesToKeep = 0,
            MaximumMessagesToProcess = 20,
            PreserveSystemMessages = true,
            PreserveLastAssistantMessage = true
        };
    }
}
