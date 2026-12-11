
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextMessageGrouperTests
{
    private readonly ContextMessageGrouper _grouper = new();

    [Fact]
    public void GroupMessages_WhenMessagesAreNormal_CreatesIndividualGroups()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "user", Content = "Question 1" },
            new() { Role = "assistant", Content = "Answer 1" },
            new() { Role = "user", Content = "Question 2" }
        };

        var options = new ContextReductionOptions
        {
            PreserveLastAssistantMessage = false
        };

        var result = _grouper.GroupMessages(messages, options);

        Assert.Equal(3, result.Count);
        Assert.Single(result[0].Messages);
        Assert.Single(result[1].Messages);
        Assert.Single(result[2].Messages);
    }

    [Fact]
    public void GroupMessages_WhenSystemMessageExists_ProtectsIt()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "system", Content = "System instructions" },
            new() { Role = "user", Content = "Hello" }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.True(result[0].IsProtected);
        Assert.False(result[1].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenSystemProtectionIsDisabled_DoesNotProtectIt()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "system", Content = "System instructions" }
        };

        var options = new ContextReductionOptions
        {
            PreserveSystemMessages = false,
            PreserveLastAssistantMessage = false
        };

        var result = _grouper.GroupMessages(messages, options);

        Assert.False(result[0].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenAssistantHasToolCalls_GroupsToolSequence()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "user", Content = "Search something" },
            new()
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "web_search"
                        }
                    }
                ]
            },
            new()
            {
                Role = "tool",
                ToolName = "web_search",
                Content = "Search result"
            },
            new()
            {
                Role = "assistant",
                Content = "Here is the answer"
            }
        };

        var options = new ContextReductionOptions
        {
            PreserveLastAssistantMessage = false
        };

        var result = _grouper.GroupMessages(messages, options);

        Assert.Equal(2, result.Count);
        Assert.Single(result[0].Messages);
        Assert.Equal(3, result[1].Messages.Count);
    }

    [Fact]
    public void GroupMessages_WhenLastAssistantMessageExists_ProtectsItsGroup()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "user", Content = "Hello" },
            new() { Role = "assistant", Content = "Response" }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.False(result[0].IsProtected);
        Assert.True(result[1].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenNoMessages_ReturnsEmptyCollection()
    {
        var result = _grouper.GroupMessages(
            new List<OllamaChatMessage>(),
            new ContextReductionOptions());

        Assert.Empty(result);
    }

    [Fact]
    public void GroupMessages_WhenMessagesIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _grouper.GroupMessages(
                null!,
                new ContextReductionOptions()));
    }

    [Fact]
    public void GroupMessages_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _grouper.GroupMessages(
                new List<OllamaChatMessage>(),
                null!));
    }

    [Fact]
    public void GroupMessages_WhenOptionsAreInvalid_ThrowsArgumentException()
    {
        var options = new ContextReductionOptions
        {
            MaximumMessagesToProcess = 0
        };

        Assert.Throws<ArgumentException>(
            () => _grouper.GroupMessages(
                new List<OllamaChatMessage>(),
                options));
    }

    [Fact]
    public void GroupMessages_WhenAssistantCallsMultipleTools_KeepsAllToolResponsesTogether()
    {
        var messages = new List<OllamaChatMessage>
        {
            new()
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "web_search"
                        }
                    },
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "get_weather"
                        }
                    }
                ]
            },
            new()
            {
                Role = "tool",
                ToolName = "web_search",
                Content = "Search result"
            },
            new()
            {
                Role = "tool",
                ToolName = "get_weather",
                Content = "Weather result"
            },
            new()
            {
                Role = "assistant",
                Content = "Combined answer"
            }
        };

        var options = new ContextReductionOptions
        {
            PreserveLastAssistantMessage = false
        };

        var result = _grouper.GroupMessages(messages, options);

        Assert.Single(result);
        Assert.Equal(4, result[0].Messages.Count);
    }

    [Fact]
    public void GroupMessages_WhenToolCallsAreChained_KeepsEntireSequenceTogether()
    {
        var messages = new List<OllamaChatMessage>
        {
            new()
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "web_search"
                        }
                    }
                ]
            },
            new()
            {
                Role = "tool",
                ToolName = "web_search",
                Content = "First result"
            },
            new()
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "analyze_results"
                        }
                    }
                ]
            },
            new()
            {
                Role = "tool",
                ToolName = "analyze_results",
                Content = "Analysis result"
            },
            new()
            {
                Role = "assistant",
                Content = "Final answer"
            }
        };

        var options = new ContextReductionOptions
        {
            PreserveLastAssistantMessage = false
        };

        var result = _grouper.GroupMessages(messages, options);

        Assert.Single(result);
        Assert.Equal(5, result[0].Messages.Count);
    }

    [Fact]
    public void GroupMessages_WhenToolResponseIsMissing_ProtectsToolSequence()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "search"
                        }
                    }
                ]
            }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.Single(result);
        Assert.True(result[0].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenToolResponseIsUnknown_ProtectsToolSequence()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "search"
                        }
                    }
                ]
            },
            new OllamaChatMessage
            {
                Role = "tool",
                ToolName = "unknown",
                Content = "Result"
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Finished"
            }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.True(result[0].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenToolResponseMatchesRequest_GroupsSequence()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "search"
                        }
                    }
                ]
            },
            new OllamaChatMessage
            {
                Role = "tool",
                ToolName = "search",
                Content = "Result"
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Finished"
            }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.Single(result);
        Assert.Equal(3, result[0].Messages.Count);
    }

    [Fact]
    public void GroupMessages_WhenToolSequenceIsInterrupted_ProtectsInterruptedMessages()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "assistant",
                ToolCalls =
                [
                    new OllamaToolCall
                    {
                        Function = new OllamaToolCallFunction
                        {
                            Name = "search"
                        }
                    }
                ]
            },
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Another request"
            },
            new OllamaChatMessage
            {
                Role = "tool",
                ToolName = "search",
                Content = "Result"
            }
        };

        var result = _grouper.GroupMessages(
            messages,
            new ContextReductionOptions());

        Assert.Single(result);
        Assert.Equal(3, result[0].Messages.Count);  
        Assert.True(result[0].IsProtected);
    }

    [Fact]
    public void GroupMessages_WhenCollectionContainsNull_ThrowsArgumentException()
    {
        var messages = new List<OllamaChatMessage>
        {
            new() { Role = "user", Content = "Hello" },
            null!
        };

        Assert.Throws<ArgumentException>(
            () => _grouper.GroupMessages(
                messages,
                new ContextReductionOptions()));
    }
}
