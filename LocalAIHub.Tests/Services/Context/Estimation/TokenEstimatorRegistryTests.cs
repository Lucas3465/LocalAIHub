
using LocalAIHub.Services.Context.Estimation;

namespace LocalAIHub.Tests.Services.Context.Estimation;

public sealed class TokenEstimatorRegistryTests
{
    [Fact]
    public void GetEstimator_ShouldReturnCompatibleEstimator()
    {
        // Arrange
        var heuristic = new HeuristicTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            [heuristic]);

        // Act
        ITokenEstimator result = registry.GetEstimator(
            "qwen2.5-coder:14b",
            "qwen2");

        // Assert
        Assert.Same(heuristic, result);
    }

    [Fact]
    public void GetEstimator_ShouldThrow_WhenNoEstimatorIsCompatible()
    {
        // Arrange
        var estimator = new TestTokenEstimator();

        var registry = new TokenEstimatorRegistry(
            [estimator]);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() =>
            registry.GetEstimator("test-model", "test"));
    }

    [Fact]
    public void Constructor_ShouldThrow_WhenNoEstimatorsAreRegistered()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            new TokenEstimatorRegistry([]));
    }

    private sealed class TestTokenEstimator : ITokenEstimator
    {
        public string Name => "Test";

        public bool CanEstimate(string modelName, string? architecture)
        {
            return false;
        }

        public TokenEstimate Estimate(
            string text,
            string modelName,
            string? architecture)
        {
            throw new NotImplementedException();
        }
    }
}
