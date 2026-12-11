
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LocalAIHub.Models;

public class OllamaModelDetails
{
    [JsonPropertyName("details")]
    public OllamaModelMetadata Details { get; set; } = new();

    [JsonPropertyName("model_info")]
    public Dictionary<string, JsonElement> ModelInfo { get; set; } = new();

    [JsonPropertyName("capabilities")]
    public List<string> Capabilities { get; set; } = new();

    public bool SupportsVision =>
        Capabilities.Contains("vision", StringComparer.OrdinalIgnoreCase);

        public bool SupportsTools =>
    Capabilities.Contains("tools", StringComparer.OrdinalIgnoreCase);

public bool SupportsCompletion =>
    Capabilities.Contains("completion", StringComparer.OrdinalIgnoreCase);

public bool SupportsEmbedding =>
    Capabilities.Contains("embedding", StringComparer.OrdinalIgnoreCase);

public bool SupportsThinking =>
    Capabilities.Contains("thinking", StringComparer.OrdinalIgnoreCase);

    public string Architecture =>
        ModelInfo.TryGetValue("general.architecture", out var value)
            ? value.ToString()
            : "Desconocida";

    public long? ParameterCount =>
        ModelInfo.TryGetValue("general.parameter_count", out var value)
            && value.TryGetInt64(out long count)
                ? count
                : null;

    public long? ContextLength
    {
        get
        {
            if (Architecture == "Desconocida")
                return null;

            string key = $"{Architecture}.context_length";

            return ModelInfo.TryGetValue(key, out var value)
                && value.TryGetInt64(out long context)
                    ? context
                    : null;
        }
    }
}

public class OllamaModelMetadata
{
    [JsonPropertyName("family")]
    public string Family { get; set; } = "";

    [JsonPropertyName("parameter_size")]
    public string ParameterSize { get; set; } = "";

    [JsonPropertyName("quantization_level")]
    public string QuantizationLevel { get; set; } = "";

    [JsonPropertyName("format")]
    public string Format { get; set; } = "";
}
