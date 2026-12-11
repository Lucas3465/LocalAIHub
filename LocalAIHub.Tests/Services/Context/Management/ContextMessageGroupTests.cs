
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextMessageGroupTests
{
    [Fact]
    public void CanBeRemoved_WhenGroupIsNotProtectedAndHasMessages_ReturnsTrue()
    {
        var group = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "user",
                    Content = "Old message"
                }
            },
            IsProtected = false
        };

        Assert.True(group.CanBeRemoved);
    }

    [Fact]
    public void CanBeRemoved_WhenGroupIsProtected_ReturnsFalse()
    {
        var group = new ContextMessageGroup
        {
            Messages = new[]
            {
                new OllamaChatMessage
                {
                    Role = "system",
                    Content = "System instructions"
                }
            },
            IsProtected = true
        };

        Assert.False(group.CanBeRemoved);
    }

    [Fact]
    public void CanBeRemoved_WhenGroupIsEmpty_ReturnsFalse()
    {
        var group = new ContextMessageGroup
        {
            Messages = Array.Empty<OllamaChatMessage>(),
            IsProtected = false
        };

        Assert.False(group.CanBeRemoved);
    }

    [Fact]
    public void Messages_DefaultValue_IsEmpty()
    {
        var group = new ContextMessageGroup();

        Assert.Empty(group.Messages);
    }

    [Fact]
    public void EstimatedTokens_PreservesAssignedValue()
    {
        var group = new ContextMessageGroup
        {
            EstimatedTokens = 250
        };

        Assert.Equal(250, group.EstimatedTokens);
    }
}
