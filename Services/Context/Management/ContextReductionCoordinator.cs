
using LocalAIHub.Services;

namespace LocalAIHub.Services.Context.Management;

public sealed class ContextReductionCoordinator
{
    private readonly ContextMessageGrouper _messageGrouper;
    private readonly ContextMessageGroupEstimator _groupEstimator;
    private readonly ContextBudgetEvaluator _budgetEvaluator;
    private readonly ContextReductionEngine _reductionEngine;

    public ContextReductionCoordinator(
        ContextMessageGrouper messageGrouper,
        ContextMessageGroupEstimator groupEstimator,
        ContextBudgetEvaluator budgetEvaluator,
        ContextReductionEngine reductionEngine)
    {
        ArgumentNullException.ThrowIfNull(messageGrouper);
        ArgumentNullException.ThrowIfNull(groupEstimator);
        ArgumentNullException.ThrowIfNull(budgetEvaluator);
        ArgumentNullException.ThrowIfNull(reductionEngine);

        _messageGrouper = messageGrouper;
        _groupEstimator = groupEstimator;
        _budgetEvaluator = budgetEvaluator;
        _reductionEngine = reductionEngine;
    }

    public ContextReductionResult Process(
        IReadOnlyList<OllamaChatMessage> messages,
        ContextBudget budget,
        ContextReductionOptions options,
        string modelName,
        string? architecture = null)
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

        var usage = new ContextUsage
        {
            ConversationTokens = (int)totalTokens
        };

        var evaluation = _budgetEvaluator.Evaluate(
            budget,
            usage);

        var effectiveOptions = new ContextReductionOptions
        {
            Strategy = options.Strategy,
            TargetTokenCount = budget.AvailableInputTokens,
            MinimumRecentMessagesToKeep = options.MinimumRecentMessagesToKeep,
            MaximumMessagesToProcess = options.MaximumMessagesToProcess,
            PreserveSystemMessages = options.PreserveSystemMessages,
            PreserveLastAssistantMessage = options.PreserveLastAssistantMessage
        };

        if (evaluation.IsWithinBudget)
{
    return new ContextReductionResult
    {
        WasReduced = false,
        Strategy = ContextReductionStrategy.None,
        OriginalTokenCount = (int)totalTokens,
        FinalTokenCount = (int)totalTokens,
        RemainingGroups = estimatedGroups,
        Notes = "The conversation is within the context budget."
    };
}

return _reductionEngine.Reduce(
    estimatedGroups,
    effectiveOptions,
    (int)totalTokens);
    }
}
