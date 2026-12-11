
namespace LocalAIHub.Services.Context.Estimation;

/// <summary>
/// Define el contrato común para estimar el consumo de tokens
/// de un contenido destinado a un modelo de lenguaje.
/// </summary>
public interface ITokenEstimator
{
    /// <summary>
    /// Identifica el estimador y su estrategia de tokenización.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Indica si este estimador puede trabajar con el modelo indicado.
    /// </summary>
    bool CanEstimate(string modelName, string? architecture);

    /// <summary>
    /// Estima la cantidad de tokens de un texto.
    /// El resultado es una estimación, no necesariamente un conteo exacto.
    /// </summary>
    TokenEstimate Estimate(
        string text,
        string modelName,
        string? architecture);
}
