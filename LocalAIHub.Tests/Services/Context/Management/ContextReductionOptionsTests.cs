
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextReductionOptionsTests
{
    [Fact]
    public void IsValid_WithDefaultValues_ReturnsTrue()
    {
        var options = new ContextReductionOptions();

        Assert.True(options.IsValid);
    }

    [Fact]
    public void IsValid_WithCustomValidValues_ReturnsTrue()
    {
        var options = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = 4000,
            MinimumRecentMessagesToKeep = 5,
            MaximumMessagesToProcess = 15,
            PreserveSystemMessages = true,
            PreserveLastAssistantMessage = true
        };

        Assert.True(options.IsValid);
    }

    [Fact]
    public void IsValid_WithUndefinedStrategy_ReturnsFalse()
    {
        var options = new ContextReductionOptions
        {
            Strategy = (ContextReductionStrategy)999
        };

        Assert.False(options.IsValid);
    }

    [Fact]
    public void IsValid_WithNegativeTargetTokenCount_ReturnsFalse()
    {
        var options = new ContextReductionOptions
        {
            TargetTokenCount = -1
        };

        Assert.False(options.IsValid);
    }

    [Fact]
    public void IsValid_WithNegativeMinimumRecentMessages_ReturnsFalse()
    {
        var options = new ContextReductionOptions
        {
            MinimumRecentMessagesToKeep = -1
        };

        Assert.False(options.IsValid);
    }

    [Fact]
    public void IsValid_WithZeroMaximumMessagesToProcess_ReturnsFalse()
    {
        var options = new ContextReductionOptions
        {
            MaximumMessagesToProcess = 0
        };

        Assert.False(options.IsValid);
    }

    [Fact]
    public void DefaultValues_AreConfiguredCorrectly()
    {
        var options = new ContextReductionOptions();

        Assert.Equal(
            ContextReductionStrategy.SummarizeAndRemoveOldestMessages,
            options.Strategy);

        Assert.Equal(0, options.TargetTokenCount);
        Assert.Equal(10, options.MinimumRecentMessagesToKeep);
        Assert.Equal(20, options.MaximumMessagesToProcess);
        Assert.True(options.PreserveSystemMessages);
        Assert.True(options.PreserveLastAssistantMessage);
    }
}
