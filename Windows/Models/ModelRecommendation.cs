
namespace LocalAIHub.Models;

public class ModelRecommendation
{
    public string Name { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string Description { get; set; } = "";

    public string Category { get; set; } = "";

    public string RecommendedQuantization { get; set; } = "";

    public long EstimatedRamBytes { get; set; }

    public long EstimatedVramBytes { get; set; }

    public string Compatibility { get; set; } = "";

    public string CompatibilityReason { get; set; } = "";

    public string PerformanceEstimate { get; set; } = "";

    public bool IsRecommended { get; set; }
}
