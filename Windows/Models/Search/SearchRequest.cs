
namespace LocalAIHub.Models.Search;

public class SearchRequest
{
    // Consulta que recibirá el proveedor de búsqueda.
    public string Query { get; set; } = "";

    // Consulta original realizada por el usuario.
    public string OriginalQuery { get; set; } = "";

    // Clasificación de la búsqueda.
    public SearchIntent Intent { get; set; } = SearchIntent.General;

    // Motivo de esta consulta específica.
    // Útil cuando el planificador genera varias consultas.
    public string Purpose { get; set; } = "";

    // Cantidad máxima de resultados solicitados.
    public int MaxResults { get; set; } = 5;

    // Preferencia temporal de la búsqueda.
    public SearchRecency Recency { get; set; } = SearchRecency.Any;

    // Idioma preferido, si corresponde.
    public string? Language { get; set; }

    // Dominios que deberían tener prioridad.
    public List<string> PreferredDomains { get; set; } = new();

    // Dominios que deben evitarse.
    public List<string> ExcludedDomains { get; set; } = new();

    public string? Technology { get; set; }

public string? TechnologyVersion { get; set; }
}

public enum SearchRecency
{
    Any,
    Day,
    Week,
    Month,
    Year
}
