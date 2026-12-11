



using System.Text.Json.Serialization;
namespace LocalAIHub.Models;

public class AppSettings
{
    // Perfil del programador
    public string DeveloperName { get; set; } = "Programador";
    public string? ProfileImagePath { get; set; }

    // Apariencia
    public string Theme { get; set; } = "Dark";

    // Ollama
    public string OllamaUrl { get; set; } = "http://localhost:11434";

    // Búsqueda en Internet
    // Búsqueda en Internet
    [JsonIgnore]
    public string TavilyApiKey { get; set; } = "";

    public string TavilyApiKeyProtected { get; set; } = "";

    // Proveedores de búsqueda
    // Proveedores de búsqueda
public string SearchProvider { get; set; } = "SearXNG";

public string SearXNGInstanceUrl { get; set; } = "";

// Búsqueda inteligente
public bool WebSearchEnabled { get; set; } = true;

public bool StrictOfflineMode { get; set; } = false;



    // Desarrollo
    public string ProjectsDirectory { get; set; } =
        Environment.GetFolderPath(
            Environment.SpecialFolder.MyDocuments
        );

    // Modelos predeterminados
    public string? CoordinatorModel { get; set; }
    public string? DeveloperModel { get; set; }
    public string? ReviewerModel { get; set; }

    // Agentes
    public bool AllowFileModifications { get; set; } = true;
    public bool RequireApprovalBeforeBuild { get; set; } = true;
    public bool CreateBackups { get; set; } = true;


}
