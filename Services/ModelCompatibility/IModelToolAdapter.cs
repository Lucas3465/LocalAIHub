
using LocalAIHub.Services;

namespace LocalAIHub.Services.ModelCompatibility;

/// <summary>
/// Contrato común para adaptar las capacidades de distintos
/// modelos Ollama a las herramientas administradas por LocalAIHub.
/// </summary>
public interface IModelToolAdapter
{

    string BuildToolInstructions(IEnumerable<OllamaToolDefinition> tools);
    /// <summary>
    /// Nombre identificador del adaptador.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Indica si el modelo puede utilizar llamadas nativas
    /// a herramientas mediante Ollama.
    /// </summary>
    bool SupportsNativeToolCalling { get; }

    /// <summary>
    /// Convierte las herramientas de LocalAIHub
    /// al formato compatible con el modelo.
    /// </summary>
    List<OllamaToolDefinition> AdaptTools(
        IEnumerable<OllamaToolDefinition> tools);

    /// <summary>
    /// Intenta interpretar una llamada a herramienta
    /// devuelta por el modelo.
    /// </summary>
    bool TryParseToolCall(
        OllamaChatResponse response,
        out List<OllamaToolCall> toolCalls);
}
