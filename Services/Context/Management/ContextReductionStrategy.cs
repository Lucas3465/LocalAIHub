
namespace LocalAIHub.Services.Context.Management;

public enum ContextReductionStrategy
{
    None = 0,

    RemoveOldestMessages = 1,

    SummarizeOldestMessages = 2,

    SummarizeAndRemoveOldestMessages = 3
}
