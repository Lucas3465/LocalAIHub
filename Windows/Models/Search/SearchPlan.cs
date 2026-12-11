
namespace LocalAIHub.Models.Search;

/// <summary>
/// Representa el plan de investigación que el coordinador
/// construye para resolver una solicitud del usuario.
/// </summary>
public class SearchPlan
{
    /// <summary>
    /// Solicitud original del usuario.
    /// </summary>
    public string OriginalRequest { get; set; } = "";

    /// <summary>
    /// Objetivo que se pretende resolver.
    /// </summary>
    public string Objective { get; set; } = "";

    /// <summary>
    /// Intención principal identificada.
    /// </summary>
    public SearchIntent Intent { get; set; } = SearchIntent.General;

    /// <summary>
    /// Indica si se necesita consultar Internet.
    /// La decisión definitiva pertenece al coordinador y sus políticas.
    /// </summary>
    public bool RequiresWebSearch { get; set; }

    /// <summary>
    /// Explicación de por qué se necesita o no Internet.
    /// </summary>
    public string DecisionReason { get; set; } = "";

    /// <summary>
    /// Tecnología o producto involucrado, si corresponde.
    /// No depende de un catálogo cerrado.
    /// </summary>
    public string? Technology { get; set; }

    /// <summary>
    /// Versión específica de la tecnología, si corresponde.
    /// </summary>
    public string? TechnologyVersion { get; set; }

    /// <summary>
    /// Consultas individuales propuestas para investigar el objetivo.
    /// </summary>
    public List<SearchRequest> Queries { get; set; } = new();

    /// <summary>
    /// Indica si la información necesita estar actualizada.
    /// </summary>
    public bool RequiresCurrentInformation { get; set; }

    /// <summary>
    /// Exige fuentes actuales y confiables para cuestiones de seguridad.
    /// </summary>
    public bool RequiresSecurityVerification { get; set; }

    /// <summary>
    /// Cantidad máxima de consultas externas permitidas.
    /// </summary>
    public int MaximumSearchQueries { get; set; } = 3;

    /// <summary>
    /// Identifica si el plan fue generado mediante análisis local,
    /// asistencia del modelo o un mecanismo alternativo.
    /// </summary>
    public SearchPlanOrigin Origin { get; set; } = SearchPlanOrigin.Host;
}

public enum SearchPlanOrigin
{
    Host,
    ModelAssisted,
    Fallback
}
