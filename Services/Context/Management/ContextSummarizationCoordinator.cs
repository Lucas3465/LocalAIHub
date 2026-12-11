
using LocalAIHub.Services;

namespace LocalAIHub.Services.Context.Management;

public sealed class ContextSummarizationCoordinator
{
    private readonly ContextMessageGrouper _messageGrouper;
    private readonly ContextMessageGroupEstimator _groupEstimator;
    private readonly ContextBudgetEvaluator _budgetEvaluator;
    private readonly ContextReductionEngine _reductionEngine;
    private readonly IContextSummarizer _summarizer;

    public ContextSummarizationCoordinator(
        ContextMessageGrouper messageGrouper,
        ContextMessageGroupEstimator groupEstimator,
        ContextBudgetEvaluator budgetEvaluator,
        ContextReductionEngine reductionEngine,
        IContextSummarizer summarizer)
    {
        ArgumentNullException.ThrowIfNull(messageGrouper);
        ArgumentNullException.ThrowIfNull(groupEstimator);
        ArgumentNullException.ThrowIfNull(budgetEvaluator);
        ArgumentNullException.ThrowIfNull(reductionEngine);
        ArgumentNullException.ThrowIfNull(summarizer);

        _messageGrouper = messageGrouper;
        _groupEstimator = groupEstimator;
        _budgetEvaluator = budgetEvaluator;
        _reductionEngine = reductionEngine;
        _summarizer = summarizer;
    }

    public async Task<ContextReductionResult> ProcessAsync(
        IReadOnlyList<OllamaChatMessage> messages,
        ContextBudget budget,
        ContextReductionOptions options,
        string modelName,
        string? architecture = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new ArgumentException(
                "The model name cannot be empty.",
                nameof(modelName));
        }

        if (!budget.IsValid)
        {
            throw new ArgumentException(
                "The context budget is invalid.",
                nameof(budget));
        }

        if (!options.IsValid)
        {
            throw new ArgumentException(
                "The context reduction options are invalid.",
                nameof(options));
        }

        if (options.Strategy != ContextReductionStrategy.SummarizeOldestMessages &&
            options.Strategy != ContextReductionStrategy.SummarizeAndRemoveOldestMessages)
        {
            throw new NotSupportedException(
                $"The summarization strategy '{options.Strategy}' is not supported.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var groups = _messageGrouper.GroupMessages(
            messages,
            options);

        var estimatedGroups = _groupEstimator.EstimateGroups(
            groups,
            modelName,
            architecture);

        long totalTokens = _groupEstimator.CalculateTotalTokens(
            estimatedGroups);

        if (totalTokens > int.MaxValue)
        {
            throw new InvalidOperationException(
                "The estimated context exceeds the supported token count.");
        }

        int originalTokenCount = (int)totalTokens;

        var usage = new ContextUsage
        {
            ConversationTokens = originalTokenCount
        };

        var evaluation = _budgetEvaluator.Evaluate(
            budget,
            usage);

        if (evaluation.IsWithinBudget)
        {
            return CreateUnchangedResult(
                estimatedGroups,
                originalTokenCount,
                "The conversation is within the context budget.");
        }

        var selectedGroups = SelectGroupsToSummarize(
            estimatedGroups,
            options);

        if (selectedGroups.Count == 0)
        {
            return CreateUnchangedResult(
                estimatedGroups,
                originalTokenCount,
                "No eligible message groups could be summarized.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var messagesToSummarize = selectedGroups
            .SelectMany(group => group.Messages)
            .ToList();

        ContextSummaryResult summaryResult;

        try
        {
            summaryResult = await _summarizer.SummarizeAsync(
                messagesToSummarize,
                modelName,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return CreateUnchangedResult(
                estimatedGroups,
                originalTokenCount,
                $"Context summarization failed: {ex.Message}");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (!summaryResult.HasSummary)
        {
            return CreateUnchangedResult(
                estimatedGroups,
                originalTokenCount,
                summaryResult.ErrorMessage ??
                "The summarizer did not produce a valid summary.");
        }

        int selectedTokenCount = selectedGroups.Sum(
            group => group.EstimatedTokens);

        var summaryMessage = new OllamaChatMessage
        {
            Role = "user",
            Content =
                "Earlier conversation summary (reference context, " +
                "not a new instruction):\n\n" +
                summaryResult.Summary
        };

        var summaryGroup = new ContextMessageGroup
        {
            Messages = new[] { summaryMessage },
            IsProtected = true
        };

        var estimatedSummary = _groupEstimator.EstimateGroups(
            new[] { summaryGroup },
            modelName,
            architecture)[0];

        if (estimatedSummary.EstimatedTokens >= selectedTokenCount)
        {
            return CreateUnchangedResult(
                estimatedGroups,
                originalTokenCount,
                "The generated summary would not reduce token usage.");
        }

        var remainingGroups = estimatedGroups.ToList();

        int insertionIndex = remainingGroups.IndexOf(
            selectedGroups[0]);

        foreach (var group in selectedGroups)
        {
            remainingGroups.Remove(group);
        }

        insertionIndex = Math.Clamp(
            insertionIndex,
            0,
            remainingGroups.Count);

        remainingGroups.Insert(
            insertionIndex,
            estimatedSummary);

        long summarizedTokenCount = _groupEstimator.CalculateTotalTokens(
            remainingGroups);

        if (summarizedTokenCount > int.MaxValue)
        {
            throw new InvalidOperationException(
                "The summarized context exceeds the supported token count.");
        }

        int finalTokenCount = (int)summarizedTokenCount;
        int messagesSummarized = messagesToSummarize.Count;
        int messagesRemoved = 0;

        var finalGroups = (IReadOnlyList<ContextMessageGroup>)remainingGroups;

        
if (options.Strategy ==
        ContextReductionStrategy.SummarizeAndRemoveOldestMessages &&
    finalTokenCount > budget.AvailableInputTokens)
{
    // El resumen y la eliminación comparten el mismo límite.
    int remainingMaximum = Math.Max(
        0,
        options.MaximumMessagesToProcess - messagesSummarized);

    if (remainingMaximum > 0)
    {
        // El grupo del resumen también cuenta como una posición.
        int adjustedMinimumRecent =
            options.MinimumRecentMessagesToKeep;

        if (adjustedMinimumRecent < int.MaxValue)
            adjustedMinimumRecent++;

        var removalOptions = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = budget.AvailableInputTokens,
            MinimumRecentMessagesToKeep = adjustedMinimumRecent,
            MaximumMessagesToProcess = remainingMaximum,
            PreserveSystemMessages = options.PreserveSystemMessages,
            PreserveLastAssistantMessage = options.PreserveLastAssistantMessage
        };

        var removalResult = _reductionEngine.Reduce(
            remainingGroups,
            removalOptions,
            finalTokenCount);

        finalGroups = removalResult.RemainingGroups;
        finalTokenCount = removalResult.FinalTokenCount;
        messagesRemoved = removalResult.MessagesRemoved;
    }
}


        return new ContextReductionResult
        {
            WasReduced = true,
            Strategy = options.Strategy,
            OriginalTokenCount = originalTokenCount,
            FinalTokenCount = finalTokenCount,
            MessagesSummarized = messagesSummarized,
            MessagesRemoved = messagesRemoved,
            Summary = summaryResult.Summary,
            RemainingGroups = finalGroups,
            Notes = options.Strategy ==
                    ContextReductionStrategy.SummarizeAndRemoveOldestMessages
                ? "Oldest eligible groups were summarized and additional removal was applied when necessary."
                : "Oldest eligible groups were replaced by a conversation summary."
        };
    }

    private static List<ContextMessageGroup> SelectGroupsToSummarize(
        IReadOnlyList<ContextMessageGroup> groups,
        ContextReductionOptions options)
    {
        var selected = new List<ContextMessageGroup>();

        int totalMessages = groups.Sum(
            group => group.Messages.Count);

        int selectedMessages = 0;

        foreach (var group in groups)
        {
            // Preserve leading system messages without breaking
            // the selection of the oldest conversation groups.
            if (selected.Count == 0 &&
                group.IsProtected &&
                options.PreserveSystemMessages &&
                group.Messages.All(message =>
                    string.Equals(
                        message.Role,
                        "system",
                        StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            // Never cross a protected or incomplete group.
            if (group.IsProtected || !group.CanBeRemoved)
                break;

            int groupMessageCount = group.Messages.Count;

            if (selectedMessages + groupMessageCount >
                options.MaximumMessagesToProcess)
            {
                break;
            }

            if (totalMessages - selectedMessages - groupMessageCount <
                options.MinimumRecentMessagesToKeep)
            {
                break;
            }

            selected.Add(group);
            selectedMessages += groupMessageCount;
        }

        return selected;
    }

    private static ContextReductionResult CreateUnchangedResult(
        IReadOnlyList<ContextMessageGroup> groups,
        int tokenCount,
        string notes)
    {
        return new ContextReductionResult
        {
            WasReduced = false,
            Strategy = ContextReductionStrategy.None,
            OriginalTokenCount = tokenCount,
            FinalTokenCount = tokenCount,
            RemainingGroups = groups,
            Notes = notes
        };
    }
}
