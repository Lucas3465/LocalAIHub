
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextSummaryResult
{
    public bool IsSuccess { get; init; }

    public string? Summary { get; init; }

    public int OriginalMessageCount { get; init; }

    public string? ErrorMessage { get; init; }

    public bool HasSummary =>
        IsSuccess &&
        !string.IsNullOrWhiteSpace(Summary);
}
