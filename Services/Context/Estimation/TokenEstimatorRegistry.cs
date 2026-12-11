
namespace LocalAIHub.Services.Context.Estimation;

/// <summary>
/// Mantiene disponibles los estimadores de tokens
/// y selecciona el más apropiado para un modelo.
/// </summary>
public sealed class TokenEstimatorRegistry
{
    private readonly List<ITokenEstimator> _estimators = [];

    public TokenEstimatorRegistry(
        IEnumerable<ITokenEstimator> estimators)
    {
        ArgumentNullException.ThrowIfNull(estimators);

        _estimators = estimators.ToList();

        if (_estimators.Count == 0)
        {
            throw new ArgumentException(
                "Debe registrarse al menos un estimador.",
                nameof(estimators));
        }
    }

    /// <summary>
    /// Selecciona el primer estimador compatible con el modelo.
    /// </summary>
    public ITokenEstimator GetEstimator(
        string modelName,
        string? architecture)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        return _estimators.FirstOrDefault(
                   estimator => estimator.CanEstimate(
                       modelName,
                       architecture))
               ?? throw new InvalidOperationException(
                   $"No existe un estimador compatible con el modelo {modelName}.");
    }
}
