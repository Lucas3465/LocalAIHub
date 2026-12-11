
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextMessageGroupEstimator
{
    private readonly ContextMessageTokenEstimator _tokenEstimator;

    public ContextMessageGroupEstimator(
        ContextMessageTokenEstimator tokenEstimator)
    {
        ArgumentNullException.ThrowIfNull(tokenEstimator);

        _tokenEstimator = tokenEstimator;
    }

    public IReadOnlyList<ContextMessageGroup> EstimateGroups(
        IReadOnlyList<ContextMessageGroup> groups,
        string modelName,
        string? architecture = null)
    {
        ArgumentNullException.ThrowIfNull(groups);

        if (string.IsNullOrWhiteSpace(modelName))
        {
            throw new ArgumentException(
                "The model name cannot be empty.",
                nameof(modelName));
        }

        var estimatedGroups = new List<ContextMessageGroup>(groups.Count);

        foreach (var group in groups)
        {
            ArgumentNullException.ThrowIfNull(group);

            var estimate = _tokenEstimator.Estimate(
                group,
                modelName,
                architecture);

            estimatedGroups.Add(new ContextMessageGroup
            {
                Messages = group.Messages,
                IsProtected = group.IsProtected,
                EstimatedTokens = estimate.TokenCount
            });
        }

        return estimatedGroups.AsReadOnly();
    }

    public long CalculateTotalTokens(
        IReadOnlyList<ContextMessageGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(groups);

        long total = 0;

        foreach (var group in groups)
        {
            ArgumentNullException.ThrowIfNull(group);

            if (group.EstimatedTokens < 0)
            {
                throw new ArgumentException(
                    "Group token estimates cannot be negative.",
                    nameof(groups));
            }

            total += group.EstimatedTokens;
        }

        return total;
    }
}
