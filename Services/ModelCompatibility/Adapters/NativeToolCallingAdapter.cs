
using LocalAIHub.Services;

namespace LocalAIHub.Services.ModelCompatibility.Adapters;

public class NativeToolCallingAdapter : IModelToolAdapter
{
    public string Name => "Native Tool Calling";

    public bool SupportsNativeToolCalling => true;

    public List<OllamaToolDefinition> AdaptTools(
        IEnumerable<OllamaToolDefinition> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);

        return tools.ToList();
    }

    public bool TryParseToolCall(
        OllamaChatResponse response,
        out List<OllamaToolCall> toolCalls)
    {
        ArgumentNullException.ThrowIfNull(response);

        toolCalls = response.Message?.ToolCalls?.ToList()
            ?? new List<OllamaToolCall>();

        return toolCalls.Count > 0;
    }

    public string BuildToolInstructions(
    IEnumerable<OllamaToolDefinition> tools)
{
    ArgumentNullException.ThrowIfNull(tools);

    return string.Empty;
}
}
