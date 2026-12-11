
namespace LocalAIHub.Models.Search;

/// <summary>
/// Contiene el contexto y las capacidades disponibles
/// al momento de procesar una solicitud.
/// </summary>
public class SearchContext
{
    /// <summary>
    /// Solicitud actual del usuario.
    /// </summary>
    public string UserRequest { get; set; } = "";

    /// <summary>
    /// Contexto relevante de la conversación actual.
    /// </summary>
    public string ConversationContext { get; set; } = "";

    /// <summary>
    /// Información relevante del proyecto activo, si existe.
    /// </summary>
    public string ProjectContext { get; set; } = "";

    /// <summary>
    /// Nombre del modelo Ollama seleccionado.
    /// </summary>
    public string ModelName { get; set; } = "";

    /// <summary>
    /// Indica si el modelo declara soporte para llamadas nativas a herramientas.
    /// No determina si LocalAIHub puede ejecutar herramientas propias.
    /// </summary>
    public bool SupportsNativeToolCalling { get; set; }

    /// <summary>
    /// Indica si existe un proveedor de búsqueda configurado.
    /// </summary>
    public bool HasSearchProvider { get; set; }

    /// <summary>
    /// Indica si el usuario activó el modo estrictamente offline.
    /// </summary>
    public bool StrictOfflineMode { get; set; }

    /// <summary>
    /// Indica si las búsquedas por Internet están habilitadas
    /// por la configuración y las políticas del host.
    /// </summary>
    public bool WebSearchEnabled { get; set; } = true;

    /// <summary>
    /// Fuentes locales disponibles para resolver la solicitud.
    /// Por ejemplo: archivos del proyecto, documentación local o caché.
    /// </summary>
    public List<string> AvailableLocalSources { get; set; } = new();

    /// <summary>
    /// Momento en que se recopiló este contexto.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
