
using LocalAIHub.Services.Context.Estimation;

namespace LocalAIHub.Tests.Services.Context.Estimation;

public sealed class HeuristicTokenEstimatorTests
{
    private readonly HeuristicTokenEstimator _estimator = new();

    [Fact]
    public void CanEstimate_ShouldReturnTrue_ForAnyModel()
    {
        // Act
        bool result = _estimator.CanEstimate(
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Estimate_ShouldReturnZero_ForEmptyText()
    {
        // Act
        TokenEstimate result = _estimator.Estimate(
            string.Empty,
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.Equal(0, result.TokenCount);
        Assert.False(result.IsExact);
        Assert.Equal("Heuristic", result.EstimatorName);
    }

    [Fact]
    public void Estimate_ShouldReturnPositiveCount_ForNonEmptyText()
    {
        // Act
        TokenEstimate result = _estimator.Estimate(
            "Este es un texto de prueba para estimar tokens.",
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.True(result.TokenCount > 0);
        Assert.False(result.IsExact);
        Assert.InRange(result.Confidence, 0.0, 1.0);
        Assert.False(string.IsNullOrWhiteSpace(result.Notes));
    }

    [Fact]
    public void Estimate_ShouldReturnConsistentResults_ForSameText()
    {
        // Arrange
        const string text = "LOCAL AI HUB token estimation test.";

        // Act
        TokenEstimate first = _estimator.Estimate(
            text,
            "qwen2.5-coder:14b",
            "qwen2");

        TokenEstimate second = _estimator.Estimate(
            text,
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.Equal(first.TokenCount, second.TokenCount);
    }
}
