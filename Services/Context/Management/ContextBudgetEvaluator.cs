
namespace LocalAIHub.Services.Context.Management;

public sealed class ContextBudgetEvaluator
{
    public ContextBudgetEvaluation Evaluate(
        ContextBudget budget,
        ContextUsage usage)
    {
        ArgumentNullException.ThrowIfNull(budget);
        ArgumentNullException.ThrowIfNull(usage);

        if (!budget.IsValid)
        {
            throw new ArgumentException(
                "The context budget is invalid.",
                nameof(budget));
        }

        if (!usage.IsValid)
        {
            throw new ArgumentException(
                "The context usage contains invalid token counts.",
                nameof(usage));
        }

        long usedTokens = usage.TotalInputTokens;
        int availableTokens = budget.AvailableInputTokens;

        long remainingTokens = (long)availableTokens - usedTokens;
        long exceededTokens = Math.Max(0L, -remainingTokens);

        return new ContextBudgetEvaluation
        {
            IsWithinBudget = usedTokens <= availableTokens,
            UsedInputTokens = usedTokens,
            AvailableInputTokens = availableTokens,
            RemainingTokens = remainingTokens,
            ExceededTokens = exceededTokens
        };
    }
}
