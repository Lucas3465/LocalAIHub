
using LocalAIHub.Services;
using LocalAIHub.Services.Context.Management;

namespace LocalAIHub.Tests.Services.Context.Management;

public sealed class OllamaContextSummarizerTests
{
    [Fact]
    public async Task SummarizeAsync_WhenSuccessful_ReturnsSummary()
    {
        var client = new FakeOllamaChatClient
        {
            Response = "Project uses Angular 20 and standalone components."
        };

        var summarizer = CreateSummarizer(client);

        var messages = new[]
        {
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Create an Angular application."
            }
        };

        var result = await summarizer.SummarizeAsync(
            messages,
            "qwen2.5-coder:14b"
        );

        Assert.True(result.IsSuccess);
        Assert.Equal(
            "Project uses Angular 20 and standalone components.",
            result.Summary
        );
        Assert.Equal(1, result.OriginalMessageCount);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task SummarizeAsync_WhenResponseIsEmpty_ReturnsFailure()
    {
        var client = new FakeOllamaChatClient
        {
            Response = " "
        };

        var summarizer = CreateSummarizer(client);

        var result = await summarizer.SummarizeAsync(
            CreateMessages(),
            "qwen2.5-coder:14b"
        );

        Assert.False(result.IsSuccess);
        Assert.Null(result.Summary);
        Assert.Contains("vacío", result.ErrorMessage);
    }

    [Fact]
    public async Task SummarizeAsync_WhenModelNameIsEmpty_ReturnsFailure()
    {
        var client = new FakeOllamaChatClient();
        var summarizer = CreateSummarizer(client);

        var result = await summarizer.SummarizeAsync(
            CreateMessages(),
            ""
        );

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.ErrorMessage);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task SummarizeAsync_WhenMessagesAreEmpty_ReturnsFailure()
    {
        var client = new FakeOllamaChatClient();
        var summarizer = CreateSummarizer(client);

        var result = await summarizer.SummarizeAsync(
            Array.Empty<OllamaChatMessage>(),
            "qwen2.5-coder:14b"
        );

        Assert.False(result.IsSuccess);
        Assert.Equal(0, result.OriginalMessageCount);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task SummarizeAsync_WhenMessagesAreNull_ThrowsArgumentNullException()
    {
        var summarizer = CreateSummarizer(
            new FakeOllamaChatClient()
        );

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => summarizer.SummarizeAsync(
                null!,
                "qwen2.5-coder:14b"
            )
        );
    }

    [Fact]
    public async Task SummarizeAsync_WhenCollectionContainsNull_ReturnsFailure()
    {
        var client = new FakeOllamaChatClient();
        var summarizer = CreateSummarizer(client);

        var messages = new OllamaChatMessage[]
        {
            new() { Role = "user", Content = "Hello" },
            null!
        };

        var result = await summarizer.SummarizeAsync(
            messages,
            "qwen2.5-coder:14b"
        );

        Assert.False(result.IsSuccess);
        Assert.Contains("nulos", result.ErrorMessage);
        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task SummarizeAsync_WhenOperationIsCancelled_ThrowsOperationCanceledException()
    {
        var client = new FakeOllamaChatClient();
        var summarizer = CreateSummarizer(client);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => summarizer.SummarizeAsync(
                CreateMessages(),
                "qwen2.5-coder:14b",
                cancellation.Token
            )
        );

        Assert.Equal(0, client.CallCount);
    }

    [Fact]
    public async Task SummarizeAsync_WhenClientThrows_ReturnsFailure()
    {
        var client = new FakeOllamaChatClient
        {
            ExceptionToThrow = new HttpRequestException(
                "Connection refused."
            )
        };

        var summarizer = CreateSummarizer(client);

        var result = await summarizer.SummarizeAsync(
            CreateMessages(),
            "qwen2.5-coder:14b"
        );

        Assert.False(result.IsSuccess);
        Assert.Null(result.Summary);
        Assert.Contains("Connection refused", result.ErrorMessage);
    }

    [Fact]
    public async Task SummarizeAsync_SendsSystemAndUserMessages()
    {
        var client = new FakeOllamaChatClient
        {
            Response = "Valid summary."
        };

        var summarizer = CreateSummarizer(client);

        await summarizer.SummarizeAsync(
            CreateMessages(),
            "qwen2.5-coder:14b"
        );

        Assert.NotNull(client.ReceivedMessages);
        Assert.Equal(2, client.ReceivedMessages.Count);
        Assert.Equal("system", client.ReceivedMessages[0].Role);
        Assert.Equal("user", client.ReceivedMessages[1].Role);
    }

    private static OllamaContextSummarizer CreateSummarizer(
        IOllamaChatClient client)
    {
        return new OllamaContextSummarizer(
            client,
            new ContextSummaryPromptBuilder()
        );
    }

    private static OllamaChatMessage[] CreateMessages()
    {
        return
        [
            new OllamaChatMessage
            {
                Role = "user",
                Content = "Create a software project."
            },
            new OllamaChatMessage
            {
                Role = "assistant",
                Content = "We will use .NET."
            }
        ];
    }

    private sealed class FakeOllamaChatClient : IOllamaChatClient
    {
        public string Response { get; set; } = "Test summary.";

        public Exception? ExceptionToThrow { get; set; }

        public int CallCount { get; private set; }

        public string? ReceivedModelName { get; private set; }

        public List<OllamaChatMessage>? ReceivedMessages { get; private set; }

        public Task<string> SendMessageAsync(
            string modelName,
            List<OllamaChatMessage> messages,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            ReceivedModelName = modelName;
            ReceivedMessages = messages;

            cancellationToken.ThrowIfCancellationRequested();

            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            return Task.FromResult(Response);
        }
    }
}
