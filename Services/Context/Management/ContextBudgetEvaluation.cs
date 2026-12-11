
namespace LocalAIHub.Services.Context.Management;

/// <summary>
/// Representa el resultado de evaluar el consumo
/// de contexto frente al presupuesto disponible.
/// </summary>
public sealed class ContextBudgetEvaluation
{
    /// <summary>
    /// Indica si el contenido cabe dentro del presupuesto.
    /// </summary>
    public bool IsWithinBudget { get; init; }

    /// <summary>
    /// Cantidad total estimada de tokens de entrada.
    /// </summary>
    public long UsedInputTokens { get; init; }

    /// <summary>
    /// Cantidad máxima de tokens disponibles para entrada.
    /// </summary>
    public int AvailableInputTokens { get; init; }

    /// <summary>
    /// Tokens restantes. Puede ser negativo si se supera el límite.
    /// </summary>
    public long RemainingTokens { get; init; }

    /// <summary>
    /// Cantidad de tokens que excede el presupuesto.
    /// Será cero si el contenido cabe.
    /// </summary>
    public long ExceededTokens { get; init; }

    /// <summary>
    /// Indica si es necesario reducir el contenido.
    /// </summary>
    public bool RequiresReduction => ExceededTokens > 0;
}
