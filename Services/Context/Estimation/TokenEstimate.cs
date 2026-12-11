
namespace LocalAIHub.Services.Context.Estimation;

/// <summary>
/// Representa el resultado de una estimación de tokens.
/// </summary>
public sealed class TokenEstimate
{
    /// <summary>
    /// Cantidad estimada de tokens.
    /// </summary>
    public int TokenCount { get; init; }

    /// <summary>
    /// Indica si el resultado es exacto o aproximado.
    /// </summary>
    public bool IsExact { get; init; }

    /// <summary>
    /// Nivel de confianza de la estimación (0.0 a 1.0).
    /// </summary>
    public double Confidence { get; init; }

    /// <summary>
    /// Identifica el método utilizado para calcular los tokens.
    /// </summary>
    public string EstimatorName { get; init; } = string.Empty;

    /// <summary>
    /// Explica cualquier limitación o consideración de la estimación.
    /// </summary>
    public string? Notes { get; init; }
}
