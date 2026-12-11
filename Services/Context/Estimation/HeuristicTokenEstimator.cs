
using System.Text.RegularExpressions;

namespace LocalAIHub.Services.Context.Estimation;

/// <summary>
/// Estimador heurístico de respaldo.
/// No utiliza el tokenizador real del modelo.
/// </summary>
public sealed class HeuristicTokenEstimator : ITokenEstimator
{
    public string Name => "Heuristic";

    public bool CanEstimate(string modelName, string? architecture)
    {
        // Es un estimador genérico de respaldo.
        return true;
    }

    public TokenEstimate Estimate(
        string text,
        string modelName,
        string? architecture)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new TokenEstimate
            {
                TokenCount = 0,
                IsExact = false,
                Confidence = 1.0,
                EstimatorName = Name,
                Notes = "El contenido está vacío."
            };
        }

        // Cuenta palabras, números y secuencias de puntuación.
        // No representa una tokenización real.
        var matches = Regex.Matches(
            text,
            @"[\p{L}\p{M}]+|\d+|[^\s\p{L}\p{M}\d]");

        int wordLikeUnits = matches.Count;

        // Margen adicional para cubrir fragmentación de palabras,
        // puntuación y diferencias entre tokenizadores.
        int estimatedTokens = (int)Math.Ceiling(
            wordLikeUnits * 1.35);

        return new TokenEstimate
        {
            TokenCount = estimatedTokens,
            IsExact = false,
            Confidence = 0.60,
            EstimatorName = Name,
            Notes = "Estimación heurística genérica. " +
                    "El consumo real depende del tokenizador del modelo."
        };
    }
}
