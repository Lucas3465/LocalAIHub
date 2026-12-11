
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class ContextSummaryPromptBuilderTests
{
    private readonly ContextSummaryPromptBuilder _builder = new();

    [Fact]
    public void BuildPrompt_WhenMessagesAreProvided_IncludesMessageContent()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Create an Angular application."
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "We will use standalone components."
            }
        };

        var result = _builder.BuildPrompt(messages);

        Assert.Contains("Create an Angular application.", result);
        Assert.Contains("We will use standalone components.", result);
    }

    [Fact]
    public void BuildPrompt_WhenMessagesHaveDifferentRoles_IncludesRoles()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Hello"
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "Hi"
            },
            new OllamaChatMessage
            {
                Role = "tool",
                ToolName = "web_search",
                Content = "Search result"
            }
        };

        var result = _builder.BuildPrompt(messages);

        Assert.Contains("ROLE: user", result);
        Assert.Contains("ROLE: assistant", result);
        Assert.Contains("ROLE: tool", result);
        Assert.Contains("TOOL: web_search", result);
    }

    [Fact]
    public void BuildPrompt_WhenToolCallsExist_IncludesNamesAndArguments()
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
                            Name = "web_search",
                            Arguments = System.Text.Json.JsonDocument
                                .Parse("""{"query":"Angular 20"}""")
                                .RootElement
                        }
                    }
                ]
            }
        };

        var result = _builder.BuildPrompt(messages);

        Assert.Contains("NAME: web_search", result);
        Assert.Contains("Angular 20", result);
    }

    [Fact]
    public void BuildPrompt_WhenImagesExist_IndicatesImagesWereNotIncluded()
    {
        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Analyze this image.",
                Images = ["base64-image-data"]
            }
        };

        var result = _builder.BuildPrompt(messages);

        Assert.Contains("IMAGES:", result);
        Assert.Contains("not included in this text summary", result);
    }

    [Fact]
    public void BuildPrompt_WhenMessagesAreEmpty_ReturnsInstructions()
    {
        var result = _builder.BuildPrompt(
            Array.Empty<OllamaChatMessage>());

        Assert.Contains("OUTPUT REQUIREMENTS:", result);
        Assert.Contains("PRESERVE THESE CATEGORIES", result);
    }

    [Fact]
    public void BuildPrompt_WhenMessagesAreNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(
            () => _builder.BuildPrompt(null!));
    }

    [Fact]
    public void BuildPrompt_WhenCollectionContainsNull_ThrowsArgumentException()
    {
        var messages = new OllamaChatMessage[]
        {
            new() { Role = "user", Content = "Hello" },
            null!
        };

        Assert.Throws<ArgumentException>(
            () => _builder.BuildPrompt(messages));
    }
}
