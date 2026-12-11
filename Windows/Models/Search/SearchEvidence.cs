
namespace LocalAIHub.Models.Search;

/// <summary>
/// Representa una evidencia recopilada durante una investigación,
/// junto con su procedencia y evaluación.
/// </summary>
public class SearchEvidence
{
    /// <summary>
    /// Título de la fuente.
    /// </summary>
    public string Title { get; set; } = "";

    /// <summary>
    /// Dirección de la fuente original.
    /// </summary>
    public string Url { get; set; } = "";

    /// <summary>
    /// Contenido o fragmento relevante obtenido de la fuente.
    /// </summary>
    public string Content { get; set; } = "";

    /// <summary>
    /// Nombre del proveedor que obtuvo la información.
    /// </summary>
    public string ProviderName { get; set; } = "";

    /// <summary>
    /// Fecha de publicación, si está disponible.
    /// </summary>
    public DateTimeOffset? PublishedAt { get; set; }

    /// <summary>
    /// Fecha en que LocalAIHub obtuvo esta evidencia.
    /// </summary>
    public DateTimeOffset RetrievedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>
    /// Nivel de confianza asignado después de evaluar la fuente.
    /// No representa una garantía de veracidad.
    /// </summary>
    public EvidenceTrustLevel TrustLevel { get; set; } =
        EvidenceTrustLevel.Unverified;

    /// <summary>
    /// Indica si la fuente coincide con la tecnología y versión investigadas.
    /// </summary>
    public bool? MatchesRequestedVersion { get; set; }

    /// <summary>
    /// Explicación de la evaluación realizada.
    /// </summary>
    public string EvaluationReason { get; set; } = "";
}

/// <summary>
/// Clasificación de confianza de una fuente de información.
/// </summary>
public enum EvidenceTrustLevel
{
    Unverified,
    Secondary,
    LikelyPrimary,
    VerifiedOfficial
}
