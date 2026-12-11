
namespace LocalAIHub.Models;

public class ModelSuggestion
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Parameters { get; set; } = "";
    public string Keywords { get; set; } = "";

    // Compatibilidad con el hardware
    public string Compatibility { get; set; } = "Sin evaluar";

    public string CompatibilityReason { get; set; } =
        "Todavía no se evaluó este modelo.";

    public string PerformanceEstimate { get; set; } =
        "Rendimiento sin evaluar.";

        public string EstimatedRamText { get; set; } = "Sin estimar";
        public string EstimatedVramText { get; set; } = "Sin estimar";

        // Capacidades del modelo
public string WebSearchCapability { get; set; } = "Sin verificar";

public string VisionCapability { get; set; } = "Sin verificar";

public string ImageGenerationCapability { get; set; } = "Sin verificar";

public string ImageEditingCapability { get; set; } = "Sin verificar";
}
