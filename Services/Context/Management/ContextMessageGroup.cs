
using LocalAIHub.Services;

namespace LocalAIHub.Services.Context.Management;

public sealed class ContextMessageGroup
{
    public IReadOnlyList<OllamaChatMessage> Messages { get; init; } =
        Array.Empty<OllamaChatMessage>();

    public int EstimatedTokens { get; init; }

    public bool IsProtected { get; init; }

    public bool CanBeRemoved => !IsProtected && Messages.Count > 0;
}
