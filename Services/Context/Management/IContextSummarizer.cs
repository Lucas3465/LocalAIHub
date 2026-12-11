
using LocalAIHub.Services;

namespace LocalAIHub.Services.Context.Management;

public interface IContextSummarizer
{
    Task<ContextSummaryResult> SummarizeAsync(
        IReadOnlyList<OllamaChatMessage> messages,
        string modelName,
        CancellationToken cancellationToken = default);
}
