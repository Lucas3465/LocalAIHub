
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextReductionEngine
{
    public ContextReductionResult Reduce(
        IReadOnlyList<ContextMessageGroup> groups,
        ContextReductionOptions options,
        int currentTokenCount)
    {
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.IsValid)
        {
            throw new ArgumentException(
                "The context reduction options are invalid.",
                nameof(options));
        }

        if (currentTokenCount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(currentTokenCount));
        }

        if (groups.Any(group => group is null))
        {
            throw new ArgumentException(
                "The group collection cannot contain null groups.",
                nameof(groups));
        }

        if (groups.Any(group => group.EstimatedTokens < 0))
        {
            throw new ArgumentException(
                "Group token estimates cannot be negative.",
                nameof(groups));
        }

        if (options.Strategy != ContextReductionStrategy.None &&
            options.Strategy != ContextReductionStrategy.RemoveOldestMessages)
        {
            throw new NotSupportedException(
                $"The reduction strategy '{options.Strategy}' is not implemented.");
        }

        if (options.Strategy == ContextReductionStrategy.None ||
            currentTokenCount <= options.TargetTokenCount)
        {
            return CreateResult(
                groups,
                currentTokenCount,
                currentTokenCount,
                0,
                false);
        }

        var remainingGroups = groups.ToList();

        int removedTokens = 0;
        int removedMessages = 0;
        int processedMessages = 0;

        for (int i = 0;
             i < remainingGroups.Count &&
             currentTokenCount - removedTokens > options.TargetTokenCount &&
             processedMessages < options.MaximumMessagesToProcess;
             i++)
        {
            var group = remainingGroups[i];

            if (group.IsProtected || !group.CanBeRemoved)
                continue;

            int groupMessageCount = group.Messages.Count;

            int remainingMessageCount = remainingGroups
                .Sum(item => item.Messages.Count);

            if (remainingMessageCount - groupMessageCount <
                options.MinimumRecentMessagesToKeep)
            {
                break;
            }

            if (processedMessages + groupMessageCount >
                options.MaximumMessagesToProcess)
            {
                break;
            }

            removedTokens = (int)Math.Min(
                int.MaxValue,
                (long)removedTokens + group.EstimatedTokens);

            removedMessages += groupMessageCount;
            processedMessages += groupMessageCount;

            remainingGroups.RemoveAt(i);
            i--;
        }

        int finalTokenCount = Math.Max(
            0,
            currentTokenCount - removedTokens);

        return CreateResult(
            remainingGroups,
            currentTokenCount,
            finalTokenCount,
            removedMessages,
            removedMessages > 0);
    }

    private static ContextReductionResult CreateResult(
        IReadOnlyList<ContextMessageGroup> remainingGroups,
        int originalTokenCount,
        int finalTokenCount,
        int removedMessages,
        bool wasReduced)
    {
        return new ContextReductionResult
        {
            WasReduced = wasReduced,
            Strategy = wasReduced
                ? ContextReductionStrategy.RemoveOldestMessages
                : ContextReductionStrategy.None,
            OriginalTokenCount = originalTokenCount,
            FinalTokenCount = finalTokenCount,
            MessagesRemoved = removedMessages,
            RemainingGroups = remainingGroups.ToList().AsReadOnly(),
            Notes = wasReduced
                ? "Oldest eligible message groups were removed."
                : "No eligible message groups could be removed."
        };
    }
}
