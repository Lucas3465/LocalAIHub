
namespace LocalAIHub.Services.Context.Management;

/// <summary>
/// Representa el consumo estimado de contexto de una solicitud.
/// </summary>
public sealed class ContextUsage
{
    /// <summary>
    /// Tokens utilizados por el historial de conversación.
    /// </summary>
    public int ConversationTokens { get; init; }

    /// <summary>
    /// Tokens utilizados por las instrucciones del sistema.
    /// </summary>
    public int SystemTokens { get; init; }

    /// <summary>
    /// Tokens utilizados por documentos adjuntos.
    /// </summary>
    public int DocumentTokens { get; init; }

    /// <summary>
    /// Tokens utilizados por resultados de herramientas.
    /// </summary>
    public int ToolTokens { get; init; }

    /// <summary>
    /// Tokens utilizados por otros contenidos adicionales.
    /// </summary>
    public int AdditionalTokens { get; init; }

    /// <summary>
    /// Consumo total estimado de entrada.
    /// </summary>
    public long TotalInputTokens =>
    (long)ConversationTokens +
    SystemTokens +
    DocumentTokens +
    ToolTokens +
    AdditionalTokens;

    /// <summary>
    /// Comprueba que todos los consumos sean válidos.
    /// </summary>
    public bool IsValid =>
        ConversationTokens >= 0 &&
        SystemTokens >= 0 &&
        DocumentTokens >= 0 &&
        ToolTokens >= 0 &&
        AdditionalTokens >= 0;
}
