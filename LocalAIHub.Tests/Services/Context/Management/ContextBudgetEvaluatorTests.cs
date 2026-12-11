
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextBudgetEvaluatorTests
{
    private readonly ContextBudgetEvaluator _evaluator = new();

    [Fact]
    public void Evaluate_WhenUsageFitsBudget_ReturnsWithinBudget()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 8192,
            ReservedOutputTokens = 1024,
            SafetyMarginTokens = 512
        };

        var usage = new ContextUsage
        {
            ConversationTokens = 3000,
            SystemTokens = 500,
            DocumentTokens = 1000,
            ToolTokens = 500,
            AdditionalTokens = 200
        };

        var result = _evaluator.Evaluate(budget, usage);

        Assert.True(result.IsWithinBudget);
        Assert.Equal(5200, result.UsedInputTokens);
        Assert.Equal(6656, result.AvailableInputTokens);
        Assert.Equal(1456, result.RemainingTokens);
        Assert.Equal(0, result.ExceededTokens);
        Assert.False(result.RequiresReduction);
    }

    [Fact]
    public void Evaluate_WhenUsageExactlyMatchesBudget_ReturnsWithinBudget()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 8192,
            ReservedOutputTokens = 1024,
            SafetyMarginTokens = 512
        };

        var usage = new ContextUsage
        {
            ConversationTokens = 6656
        };

        var result = _evaluator.Evaluate(budget, usage);

        Assert.True(result.IsWithinBudget);
        Assert.Equal(0, result.RemainingTokens);
        Assert.Equal(0, result.ExceededTokens);
        Assert.False(result.RequiresReduction);
    }

    [Fact]
    public void Evaluate_WhenUsageExceedsBudget_ReturnsExceededTokens()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 8192,
            ReservedOutputTokens = 1024,
            SafetyMarginTokens = 512
        };

        var usage = new ContextUsage
        {
            ConversationTokens = 7000
        };

        var result = _evaluator.Evaluate(budget, usage);

        Assert.False(result.IsWithinBudget);
        Assert.Equal(-344, result.RemainingTokens);
        Assert.Equal(344, result.ExceededTokens);
        Assert.True(result.RequiresReduction);
    }

    [Fact]
    public void Evaluate_WhenUsageIsZero_ReturnsAllTokensAvailable()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 4096,
            ReservedOutputTokens = 512,
            SafetyMarginTokens = 256
        };

        var usage = new ContextUsage();

        var result = _evaluator.Evaluate(budget, usage);

        Assert.True(result.IsWithinBudget);
        Assert.Equal(0, result.UsedInputTokens);
        Assert.Equal(3328, result.RemainingTokens);
        Assert.Equal(0, result.ExceededTokens);
    }

    [Fact]
    public void Evaluate_WhenBudgetIsInvalid_ThrowsArgumentException()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 4096,
            ReservedOutputTokens = 4096,
            SafetyMarginTokens = 256
        };

        var usage = new ContextUsage();

        Assert.Throws<ArgumentException>(
            () => _evaluator.Evaluate(budget, usage));
    }

    [Fact]
    public void Evaluate_WhenUsageIsInvalid_ThrowsArgumentException()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 4096,
            ReservedOutputTokens = 512,
            SafetyMarginTokens = 256
        };

        var usage = new ContextUsage
        {
            ConversationTokens = -1
        };

        Assert.Throws<ArgumentException>(
            () => _evaluator.Evaluate(budget, usage));
    }

    [Fact]
    public void Evaluate_WhenUsageIsVeryLarge_DoesNotOverflow()
    {
        var budget = new ContextBudget
        {
            TotalTokens = 8192,
            ReservedOutputTokens = 1024,
            SafetyMarginTokens = 512
        };

        var usage = new ContextUsage
        {
            ConversationTokens = int.MaxValue,
            SystemTokens = int.MaxValue,
            DocumentTokens = int.MaxValue,
            ToolTokens = int.MaxValue,
            AdditionalTokens = int.MaxValue
        };

        var result = _evaluator.Evaluate(budget, usage);

        Assert.False(result.IsWithinBudget);
        Assert.True(result.ExceededTokens > int.MaxValue);
        Assert.Equal(
            (long)int.MaxValue * 5,
            result.UsedInputTokens);
    }
}
