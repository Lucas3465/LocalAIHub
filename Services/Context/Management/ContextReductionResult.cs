
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextReductionResult
{
    public bool WasReduced { get; init; }

    public ContextReductionStrategy Strategy { get; init; }

    public int OriginalTokenCount { get; init; }

    public int FinalTokenCount { get; init; }

    public int TokensSaved =>
        Math.Max(0, OriginalTokenCount - FinalTokenCount);

    public int MessagesRemoved { get; init; }

    public int MessagesSummarized { get; init; }

    public string? Summary { get; init; }

    public string? Notes { get; init; }

    public IReadOnlyList<ContextMessageGroup> RemainingGroups { get; init; } =
    Array.Empty<ContextMessageGroup>();
}
