
namespace LocalAIHub.Models.Search;

public class SearchResult
{
    public string Title { get; set; } = "";

    public string Url { get; set; } = "";

    public string Content { get; set; } = "";

    // Fecha de publicación, si el proveedor la proporciona.
    public DateTimeOffset? PublishedDate { get; set; }

    // Puntuación de relevancia, si está disponible.
    public double? Score { get; set; }

    // Proveedor que encontró el resultado.
    public string ProviderName { get; set; } = "";

    // Motor de búsqueda que encontró el resultado.
    public string? Engine { get; set; }

    // Categoría proporcionada por el proveedor.
    public string? Category { get; set; }
}
