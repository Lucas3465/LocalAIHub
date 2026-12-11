
using LocalAIHub.Services.Context.Estimation;

namespace LocalAIHub.Tests.Services.Context.Estimation;

public sealed class TokenEstimationServiceTests
{
    [Fact]
    public void Estimate_ShouldUseRegisteredEstimator()
    {
        // Arrange
        var heuristic = new HeuristicTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            [heuristic]);

        var service = new TokenEstimationService(registry);

        // Act
        TokenEstimate result = service.Estimate(
            "Este es un texto de prueba.",
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.True(result.TokenCount > 0);
        Assert.Equal("Heuristic", result.EstimatorName);
        Assert.False(result.IsExact);
    }

    [Fact]
    public void Estimate_ShouldThrow_WhenTextIsNull()
    {
        // Arrange
        var registry = new TokenEstimatorRegistry(
            [new HeuristicTokenEstimator()]);

        var service = new TokenEstimationService(registry);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            service.Estimate(
                null!,
                "qwen2.5-coder:14b"));
    }

    [Fact]
    public void Estimate_ShouldThrow_WhenModelNameIsEmpty()
    {
        // Arrange
        var registry = new TokenEstimatorRegistry(
            [new HeuristicTokenEstimator()]);

        var service = new TokenEstimationService(registry);

        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            service.Estimate(
                "Texto de prueba",
                string.Empty));
    }
}
