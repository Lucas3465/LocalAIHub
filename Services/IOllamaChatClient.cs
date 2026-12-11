
namespace LocalAIHub.Services;

public interface IOllamaChatClient
{
    Task<string> SendMessageAsync(
        string modelName,
        List<OllamaChatMessage> messages,
        CancellationToken cancellationToken = default);
}
