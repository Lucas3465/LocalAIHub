
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextReductionOptions
{
    public ContextReductionStrategy Strategy { get; init; } =
        ContextReductionStrategy.SummarizeAndRemoveOldestMessages;

    public int TargetTokenCount { get; init; }

    public int MinimumRecentMessagesToKeep { get; init; } = 10;

    public int MaximumMessagesToProcess { get; init; } = 20;

    public bool PreserveSystemMessages { get; init; } = true;

    public bool PreserveLastAssistantMessage { get; init; } = true;

    public bool IsValid =>
        Enum.IsDefined(Strategy) &&
        TargetTokenCount >= 0 &&
        MinimumRecentMessagesToKeep >= 0 &&
        MaximumMessagesToProcess > 0;
}
