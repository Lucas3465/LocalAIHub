
using System.Text.Json;
using LocalAIHub.Services;
using System.Text;
namespace LocalAIHub.Services.ModelCompatibility.Adapters;

public class PromptBasedToolAdapter : IModelToolAdapter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public string Name => "Prompt-Based Tool Calling";

    public bool SupportsNativeToolCalling => false;

    public List<OllamaToolDefinition> AdaptTools(
        IEnumerable<OllamaToolDefinition> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);

        // Las herramientas se describirán mediante instrucciones
        // en el prompt, no mediante el protocolo nativo de Ollama.
        return new List<OllamaToolDefinition>();
    }

    public bool TryParseToolCall(
        OllamaChatResponse response,
        out List<OllamaToolCall> toolCalls)
    {
        ArgumentNullException.ThrowIfNull(response);

        toolCalls = new List<OllamaToolCall>();

        string? content = response.Message?.Content;

        if (string.IsNullOrWhiteSpace(content))
            return false;

        try
        {
            toolCalls = JsonSerializer.Deserialize<List<OllamaToolCall>>(
                content,
                JsonOptions
            ) ?? new List<OllamaToolCall>();

            return toolCalls.Count > 0;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public string BuildToolInstructions(
    IEnumerable<OllamaToolDefinition> tools)
{
    ArgumentNullException.ThrowIfNull(tools);

    var serializedTools = JsonSerializer.Serialize(
        tools,
        JsonOptions
    );

    var instructions = new StringBuilder();

    instructions.AppendLine(
        "LocalAIHub dispone de las siguientes herramientas:"
    );

    instructions.AppendLine(serializedTools);

    instructions.AppendLine();
    instructions.AppendLine(
        "Si necesitás utilizar una herramienta, respondé exclusivamente "
        + "con un JSON que contenga una lista de llamadas."
    );

    instructions.AppendLine(
        "Cada llamada debe utilizar esta estructura:"
    );

    instructions.AppendLine(
        """[{"function":{"name":"nombre_herramienta","arguments":{"parametro":"valor"}}}]"""
    );

    instructions.AppendLine(
        "No inventes herramientas ni parámetros. "
        + "Si no necesitás herramientas, respondé normalmente."
    );

    return instructions.ToString();
}
}
