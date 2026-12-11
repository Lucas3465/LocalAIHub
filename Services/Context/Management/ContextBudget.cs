
namespace LocalAIHub.Services.Context.Management;

/// <summary>
/// Representa la distribución del presupuesto de contexto
/// disponible para una solicitud a un modelo.
/// </summary>
public sealed class ContextBudget
{
    /// <summary>
    /// Capacidad máxima de contexto configurada para la solicitud.
    /// </summary>
    public int TotalTokens { get; init; }

    /// <summary>
    /// Tokens reservados para generar la respuesta.
    /// </summary>
    public int ReservedOutputTokens { get; init; }

    /// <summary>
    /// Tokens reservados como margen de seguridad.
    /// </summary>
    public int SafetyMarginTokens { get; init; }

    /// <summary>
    /// Tokens disponibles para el contenido de entrada.
    /// </summary>
    public int AvailableInputTokens =>
    (int)Math.Max(
        0L,
        (long)TotalTokens -
        ReservedOutputTokens -
        SafetyMarginTokens);

    /// <summary>
    /// Comprueba si una cantidad de tokens cabe en el presupuesto.
    /// </summary>
    public bool CanFit(int estimatedTokens)
    {
        return estimatedTokens >= 0 &&
               estimatedTokens <= AvailableInputTokens;
    }

    /// <summary>
    /// Indica si el presupuesto tiene una configuración válida.
    /// </summary>
    public bool IsValid =>
    TotalTokens > 0 &&
    ReservedOutputTokens >= 0 &&
    SafetyMarginTokens >= 0 &&
    (long)ReservedOutputTokens + SafetyMarginTokens < TotalTokens;
}
