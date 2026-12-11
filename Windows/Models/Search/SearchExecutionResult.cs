
namespace LocalAIHub.Models.Search;

/// <summary>
/// Resultado completo de una ejecución del sistema
/// de búsqueda inteligente.
/// </summary>
public class SearchExecutionResult
{

    public AuthorizedSearchExecution? Authorization { get; set; }
    /// <summary>
    /// Indica si la ejecución pudo completarse correctamente.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Estado final de la ejecución.
    /// </summary>
    public SearchExecutionStatus Status { get; set; } =
        SearchExecutionStatus.NotStarted;

    /// <summary>
    /// Plan utilizado durante la ejecución.
    /// </summary>
    public SearchPlan? Plan { get; set; }

    /// <summary>
    /// Decisión tomada por las políticas del sistema.
    /// </summary>
    public SearchDecision? Decision { get; set; }

    /// <summary>
    /// Evidencias recopiladas durante la investigación.
    /// </summary>
    public List<SearchEvidence> Evidence { get; set; } = new();

    /// <summary>
    /// Indica si se utilizaron resultados de la caché.
    /// </summary>
    public bool UsedCache { get; set; }

    /// <summary>
    /// Indica si se utilizaron recursos locales.
    /// </summary>
    public bool UsedLocalResources { get; set; }

    /// <summary>
    /// Cantidad de consultas externas ejecutadas.
    /// </summary>
    public int ExecutedSearchQueries { get; set; }

    /// <summary>
    /// Mensaje explicativo del resultado.
    /// </summary>
    public string Message { get; set; } = "";

    /// <summary>
    /// Errores o limitaciones encontrados durante la ejecución.
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Fecha y hora de finalización.
    /// </summary>
    public DateTimeOffset CompletedAt { get; set; } =
        DateTimeOffset.UtcNow;
}

/// <summary>
/// Estados posibles de una ejecución de búsqueda inteligente.
/// </summary>
public enum SearchExecutionStatus
{
    NotStarted,
    Completed,
    CompletedWithWarnings,
    LocalOnly,
    CacheOnly,
    Offline,
    ProviderUnavailable,
    WebSearchDisabled,
    NoResults,
    Failed
}
