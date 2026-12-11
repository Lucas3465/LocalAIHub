
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Estimation;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextSummarizationCoordinatorTests
{
    [Fact]
    public async Task ProcessAsync_WhenWithinBudget_DoesNotSummarize()
    {
        var summarizer = new FakeContextSummarizer();
        var coordinator = CreateCoordinator(summarizer);

        var result = await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(10000),
            CreateOptions(),
            "test-model");

        Assert.False(result.WasReduced);
        Assert.Equal(0, summarizer.CallCount);
        Assert.Equal(4, result.RemainingGroups.Sum(g => g.Messages.Count));
    }

    [Fact]
    public async Task ProcessAsync_WhenSummaryIsSuccessful_ReplacesOldGroups()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = "The project uses .NET and Angular."
        };

        var coordinator = CreateCoordinator(summarizer);

        var result = await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(250),
            CreateOptions(),
            "test-model");

        Assert.True(result.WasReduced);
        Assert.Equal(1, summarizer.CallCount);
        Assert.Equal(2, result.MessagesSummarized);
        Assert.NotNull(result.Summary);
        Assert.Contains(
            result.RemainingGroups.SelectMany(g => g.Messages),
            message => message.Content.Contains("The project uses .NET"));
    }

    [Fact]
    public async Task ProcessAsync_WhenSuccessful_PreservesRecentMessages()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = "Compact summary."
        };

        var coordinator = CreateCoordinator(summarizer);

        var result = await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(250),
            CreateOptions(),
            "test-model");

        var remainingMessages = result.RemainingGroups
            .SelectMany(group => group.Messages)
            .ToList();

        Assert.Contains(
            remainingMessages,
            message => message.Content == "Recent user message.");

        Assert.Contains(
            remainingMessages,
            message => message.Content == "Recent assistant message.");
    }

    [Fact]
    public async Task ProcessAsync_WhenSummarizerFails_PreservesOriginalGroups()
    {
        var summarizer = new FakeContextSummarizer
        {
            Result = new ContextSummaryResult
            {
                IsSuccess = false,
                ErrorMessage = "Ollama unavailable."
            }
        };

        var coordinator = CreateCoordinator(summarizer);
        var messages = CreateMessages();

        var result = await coordinator.ProcessAsync(
            messages,
            CreateBudget(250),
            CreateOptions(),
            "test-model");

        Assert.False(result.WasReduced);
        Assert.Equal(4, result.RemainingGroups.Sum(g => g.Messages.Count));
        Assert.Equal(
            messages.Select(m => m.Content),
            result.RemainingGroups
                .SelectMany(g => g.Messages)
                .Select(m => m.Content));
    }

    [Fact]
    public async Task ProcessAsync_WhenSummaryDoesNotReduceTokens_KeepsOriginalGroups()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = string.Join(
                " ",
                Enumerable.Repeat("unnecessary", 1000))
        };

        var coordinator = CreateCoordinator(summarizer);

        var result = await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(250),
            CreateOptions(),
            "test-model");

        Assert.False(result.WasReduced);
        Assert.Equal(4, result.RemainingGroups.Sum(g => g.Messages.Count));
    }

    [Fact]
    public async Task ProcessAsync_WhenMinimumRecentMessagesPreventsSelection_DoesNotSummarize()
    {
        var summarizer = new FakeContextSummarizer();
        var coordinator = CreateCoordinator(summarizer);

        var options = CreateOptions(
            minimumRecentMessages: 4);

        var result = await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(250),
            options,
            "test-model");

        Assert.False(result.WasReduced);
        Assert.Equal(0, summarizer.CallCount);
    }

    [Fact]
    public async Task ProcessAsync_RespectsMaximumMessagesToProcess()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = "Compact summary."
        };

        var coordinator = CreateCoordinator(summarizer);

        var options = CreateOptions(
            maximumMessagesToProcess: 1);

        await coordinator.ProcessAsync(
            CreateMessages(),
            CreateBudget(250),
            options,
            "test-model");

        Assert.Equal(1, summarizer.CallCount);
        Assert.Single(summarizer.ReceivedMessages!);
    }

    [Fact]
    public async Task ProcessAsync_SummarizeAndRemove_SharesMaximumProcessingLimit()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = "Short summary."
        };

        var coordinator = CreateCoordinator(summarizer);

        string largeRecentContent = string.Join(
            " ",
            Enumerable.Repeat("recentmessage", 100));

        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = string.Join(" ", Enumerable.Repeat("oldmessage", 100))
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = string.Join(" ", Enumerable.Repeat("oldmessage", 100))
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = largeRecentContent
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = largeRecentContent
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Recent assistant message."
            }
        };

        var options = CreateOptions(
            minimumRecentMessages: 1,
            maximumMessagesToProcess: 2,
            strategy: ContextReductionStrategy.SummarizeAndRemoveOldestMessages);

        var result = await coordinator.ProcessAsync(
            messages,
            CreateBudget(150),
            options,
            "test-model");

        Assert.True(result.WasReduced);
        Assert.Equal(2, result.MessagesSummarized);
        Assert.Equal(0, result.MessagesRemoved);

        var remainingMessages = result.RemainingGroups
            .SelectMany(group => group.Messages)
            .ToList();

        Assert.Equal(
            2,
            remainingMessages.Count(
                message => message.Content == largeRecentContent));
    }

    [Fact]
    public async Task ProcessAsync_SummarizeAndRemove_PreservesMinimumRecentMessages()
    {
        var summarizer = new FakeContextSummarizer
        {
            Summary = "Short summary."
        };

        var coordinator = CreateCoordinator(summarizer);

        string largeRecentContent = string.Join(
            " ",
            Enumerable.Repeat("recentmessage", 100));

        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = string.Join(" ", Enumerable.Repeat("oldmessage", 100))
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = string.Join(" ", Enumerable.Repeat("oldmessage", 100))
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = largeRecentContent
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Recent assistant message."
            }
        };

        var options = CreateOptions(
            minimumRecentMessages: 2,
            maximumMessagesToProcess: 20,
            strategy: ContextReductionStrategy.SummarizeAndRemoveOldestMessages);

        var result = await coordinator.ProcessAsync(
            messages,
            CreateBudget(150),
            options,
            "test-model");

        Assert.True(result.WasReduced);
        Assert.Equal(2, result.MessagesSummarized);
        Assert.Equal(0, result.MessagesRemoved);

        var remainingMessages = result.RemainingGroups
            .SelectMany(group => group.Messages)
            .ToList();

        Assert.Contains(
            remainingMessages,
            message => message.Content == largeRecentContent);

        Assert.Contains(
            remainingMessages,
            message => message.Content == "Recent assistant message.");
    }

    [Fact]
    public async Task ProcessAsync_WhenCancelled_ThrowsOperationCanceledException()
    {
        var summarizer = new FakeContextSummarizer();
        var coordinator = CreateCoordinator(summarizer);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => coordinator.ProcessAsync(
                CreateMessages(),
                CreateBudget(250),
                CreateOptions(),
                "test-model",
                cancellationToken: cancellation.Token));

        Assert.Equal(0, summarizer.CallCount);
    }

    [Fact]
    public async Task ProcessAsync_WhenStrategyIsNotSupported_ThrowsNotSupportedException()
    {
        var coordinator = CreateCoordinator(
            new FakeContextSummarizer());

        var options = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = 100,
            MinimumRecentMessagesToKeep = 2,
            MaximumMessagesToProcess = 20
        };

        await Assert.ThrowsAsync<NotSupportedException>(
            () => coordinator.ProcessAsync(
                CreateMessages(),
                CreateBudget(250),
                options,
                "test-model"));
    }

    private static ContextSummarizationCoordinator CreateCoordinator(
        IContextSummarizer summarizer)
    {
        var registry = new TokenEstimatorRegistry(
            new ITokenEstimator[]
            {
                new HeuristicTokenEstimator()
            });

        var tokenService = new TokenEstimationService(registry);

        var messageEstimator = new ContextMessageTokenEstimator(
            tokenService);

        var groupEstimator = new ContextMessageGroupEstimator(
            messageEstimator);

        return new ContextSummarizationCoordinator(
            new ContextMessageGrouper(),
            groupEstimator,
            new ContextBudgetEvaluator(),
            new ContextReductionEngine(),
            summarizer);
    }

    private static ContextBudget CreateBudget(int totalTokens)
    {
        return new ContextBudget
        {
            TotalTokens = totalTokens,
            ReservedOutputTokens = 50,
            SafetyMarginTokens = 50
        };
    }

    private static ContextReductionOptions CreateOptions(
        int minimumRecentMessages = 2,
        int maximumMessagesToProcess = 20,
        ContextReductionStrategy strategy =
            ContextReductionStrategy.SummarizeOldestMessages)
    {
        return new ContextReductionOptions
        {
            Strategy = strategy,
            TargetTokenCount = 0,
            MinimumRecentMessagesToKeep = minimumRecentMessages,
            MaximumMessagesToProcess = maximumMessagesToProcess,
            PreserveSystemMessages = true,
            PreserveLastAssistantMessage = true
        };
    }

    private static OllamaChatMessage[] CreateMessages()
    {
        string oldContent = string.Join(
            " ",
            Enumerable.Repeat("oldmessage", 100));

        return
        [
            new OllamaChatMessage
            {
                Role = "user",
                Content = oldContent
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = oldContent
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Recent user message."
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Recent assistant message."
            }
        ];
    }

    private sealed class FakeContextSummarizer : IContextSummarizer
    {
        public string Summary { get; set; } = "Compact summary.";

        public ContextSummaryResult? Result { get; set; }

        public int CallCount { get; private set; }

        public IReadOnlyList<OllamaChatMessage>? ReceivedMessages { get; private set; }

        public Task<ContextSummaryResult> SummarizeAsync(
            IReadOnlyList<OllamaChatMessage> messages,
            string modelName,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            ReceivedMessages = messages.ToList();

            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(Result ?? new ContextSummaryResult
            {
                IsSuccess = true,
                Summary = Summary,
                OriginalMessageCount = messages.Count
            });
        }
    }
}
