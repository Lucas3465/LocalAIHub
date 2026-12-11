
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextReductionEngineTests
{
    private readonly ContextReductionEngine _engine = new();

    [Fact]
    public void Reduce_WhenContextExceedsTarget_RemovesOldestGroups()
    {
        var groups = new[]
        {
            CreateGroup(100, "Old message"),
            CreateGroup(100, "Recent message"),
            CreateGroup(100, "Latest message")
        };

        var result = _engine.Reduce(
            groups,
            CreateOptions(target: 200),
            currentTokenCount: 300);

        Assert.True(result.WasReduced);
        Assert.Equal(100, result.TokensSaved);
        Assert.Equal(200, result.FinalTokenCount);
        Assert.Equal(1, result.MessagesRemoved);
        Assert.Equal(
            ContextReductionStrategy.RemoveOldestMessages,
            result.Strategy);
    }

    [Fact]
    public void Reduce_WhenGroupIsProtected_KeepsIt()
    {
        var groups = new[]
        {
            CreateGroup(100, "Protected", isProtected: true),
            CreateGroup(100, "Removable")
        };

        var result = _engine.Reduce(
            groups,
            CreateOptions(target: 100),
            currentTokenCount: 200);

        Assert.True(result.WasReduced);
        Assert.Equal(1, result.MessagesRemoved);
        Assert.Equal(100, result.FinalTokenCount);
    }

    [Fact]
    public void Reduce_WhenStrategyIsNone_DoesNotReduce()
    {
        var groups = new[]
        {
            CreateGroup(100, "Message")
        };

        var options = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.None,
            TargetTokenCount = 0
        };

        var result = _engine.Reduce(groups, options, 100);

        Assert.False(result.WasReduced);
        Assert.Equal(100, result.FinalTokenCount);
        Assert.Equal(0, result.MessagesRemoved);
    }

    [Fact]
    public void Reduce_WhenContextIsWithinTarget_DoesNotReduce()
    {
        var groups = new[]
        {
            CreateGroup(100, "Message")
        };

        var result = _engine.Reduce(
            groups,
            CreateOptions(target: 200),
            currentTokenCount: 100);

        Assert.False(result.WasReduced);
        Assert.Equal(100, result.FinalTokenCount);
    }

    [Fact]
    public void Reduce_RespectsMinimumGroupsToKeep()
    {
        var groups = new[]
        {
            CreateGroup(100, "Old"),
            CreateGroup(100, "Recent")
        };

        var options = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = 0,
            MinimumRecentMessagesToKeep = 2
        };

        var result = _engine.Reduce(groups, options, 200);

        Assert.False(result.WasReduced);
        Assert.Equal(200, result.FinalTokenCount);
    }


[Fact]
public void Reduce_ReturnsRemainingGroupsWithoutModifyingOriginalCollection()
{
    var oldGroup = CreateGroup(100, "Old");
    var recentGroup = CreateGroup(100, "Recent");

    var groups = new[] { oldGroup, recentGroup };

    var result = _engine.Reduce(
        groups,
        CreateOptions(target: 100),
        currentTokenCount: 200);

    Assert.Single(result.RemainingGroups);
    Assert.Same(recentGroup, result.RemainingGroups[0]);

    // La colección original permanece intacta.
    Assert.Equal(2, groups.Length);
    Assert.Same(oldGroup, groups[0]);
}

[Fact]
public void Reduce_RespectsMinimumRecentMessagesAcrossGroups()
{
    var groups = new[]
    {
        new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage { Role = "user", Content = "Old 1" },
                new OllamaChatMessage { Role = "assistant", Content = "Old 2" }
            },
            EstimatedTokens = 100
        },
        CreateGroup(100, "Recent")
    };

    var options = new ContextReductionOptions
    {
        Strategy = ContextReductionStrategy.RemoveOldestMessages,
        TargetTokenCount = 0,
        MinimumRecentMessagesToKeep = 2,
        MaximumMessagesToProcess = 20
    };

    var result = _engine.Reduce(groups, options, 200);

    Assert.False(result.WasReduced);
    Assert.Equal(3, result.RemainingGroups.Sum(
        group => group.Messages.Count));
}

[Fact]
public void Reduce_DoesNotExceedMaximumMessagesToProcess()
{
    var groups = new[]
    {
        new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage { Role = "user", Content = "Old 1" },
                new OllamaChatMessage { Role = "assistant", Content = "Old 2" }
            },
            EstimatedTokens = 100
        },
        CreateGroup(100, "Recent")
    };

    var options = new ContextReductionOptions
    {
        Strategy = ContextReductionStrategy.RemoveOldestMessages,
        TargetTokenCount = 0,
        MinimumRecentMessagesToKeep = 0,
        MaximumMessagesToProcess = 1
    };

    var result = _engine.Reduce(groups, options, 200);

    Assert.False(result.WasReduced);
    Assert.Equal(3, result.RemainingGroups.Sum(
        group => group.Messages.Count));
}

[Fact]
public void Reduce_WhenSummaryStrategyIsRequested_ThrowsNotSupportedException()
{
    var options = new ContextReductionOptions
    {
        Strategy = ContextReductionStrategy.SummarizeOldestMessages,
        TargetTokenCount = 0
    };

    Assert.Throws<NotSupportedException>(
        () => _engine.Reduce(
            new[] { CreateGroup(100, "Message") },
            options,
            100));
}


    [Fact]
    public void Reduce_RespectsMaximumMessagesToProcess()
    {
        var groups = new[]
        {
            CreateGroup(100, "Old"),
            CreateGroup(100, "Middle"),
            CreateGroup(100, "Recent")
        };

        var options = new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = 0,
            MinimumRecentMessagesToKeep = 0,
            MaximumMessagesToProcess = 1
        };

        var result = _engine.Reduce(groups, options, 300);

        Assert.Equal(100, result.TokensSaved);
        Assert.Equal(200, result.FinalTokenCount);
        Assert.Equal(1, result.MessagesRemoved);
    }

    [Fact]
    public void Reduce_WhenGroupsAreEmpty_DoesNotReduce()
    {
        var result = _engine.Reduce(
            Array.Empty<ContextMessageGroup>(),
            CreateOptions(target: 0),
            currentTokenCount: 100);

        Assert.False(result.WasReduced);
        Assert.Equal(100, result.FinalTokenCount);
    }

    [Fact]
    public void Reduce_WhenGroupsAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _engine.Reduce(
                null!,
                CreateOptions(),
                100));
    }

    [Fact]
    public void Reduce_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _engine.Reduce(
                Array.Empty<ContextMessageGroup>(),
                null!,
                100));
    }

    [Fact]
    public void Reduce_WhenTokenCountIsNegative_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _engine.Reduce(
                Array.Empty<ContextMessageGroup>(),
                CreateOptions(),
                -1));
    }

    [Fact]
    public void Reduce_WhenGroupIsNull_ThrowsArgumentException()
    {
        var groups = new ContextMessageGroup[] { null! };

        Assert.Throws<ArgumentException>(
            () => _engine.Reduce(
                groups,
                CreateOptions(),
                100));
    }

    [Fact]
    public void Reduce_WhenGroupEstimateIsNegative_ThrowsArgumentException()
    {
        var groups = new[]
        {
            CreateGroup(-1, "Invalid")
        };

        Assert.Throws<ArgumentException>(
            () => _engine.Reduce(
                groups,
                CreateOptions(),
                100));
    }

    private static ContextMessageGroup CreateGroup(
        int tokens,
        string content,
        bool isProtected = false)
    {
        return new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "user",
                    Content = content
                }
            },
            EstimatedTokens = tokens,
            IsProtected = isProtected
        };
    }

    private static ContextReductionOptions CreateOptions(
        int target = 0)
    {
        return new ContextReductionOptions
        {
            Strategy = ContextReductionStrategy.RemoveOldestMessages,
            TargetTokenCount = target,
            MinimumRecentMessagesToKeep = 0,
            MaximumMessagesToProcess = 20
        };
    }

}
