
namespace LocalAIHub.Services.Context.Estimation;

/// <summary>
/// Servicio centralizado para estimar el consumo de tokens.
/// </summary>
public sealed class TokenEstimationService
{
    private readonly TokenEstimatorRegistry _registry;

    public TokenEstimationService(
        TokenEstimatorRegistry registry)
    {
        _registry = registry ??
            throw new ArgumentNullException(nameof(registry));
    }

    /// <summary>
    /// Estima el consumo de tokens de un contenido
    /// utilizando el estimador más adecuado.
    /// </summary>
    public TokenEstimate Estimate(
        string text,
        string modelName,
        string? architecture = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        var estimator = _registry.GetEstimator(
            modelName,
            architecture);

        return estimator.Estimate(
            text,
            modelName,
            architecture);
    }
}
