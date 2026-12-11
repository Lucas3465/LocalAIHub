
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using LocalAIHub.Models;

namespace LocalAIHub.Services;

public class ModelCatalogService
{
    private static readonly HttpClient _httpClient = new()
    {
        BaseAddress = new Uri("https://ollama.kinduff.com/"),
        Timeout = TimeSpan.FromSeconds(20)
    };

    private readonly SemaphoreSlim _loadLock = new(1, 1);

    private bool _catalogLoaded;
    private List<ModelSuggestion> _remoteModels = [];

    private readonly List<ModelSuggestion> _localModels =
    [
        new()
        {
            Name = "qwen2.5-coder:14b",
            Description = "Modelo especializado en programación y desarrollo.",
            Parameters = "14B parámetros",
            Keywords = "qwen coder codigo programación desarrollo"
        },
        new()
        {
            Name = "qwen2.5:14b",
            Description = "Modelo generalista para razonamiento y tareas variadas.",
            Parameters = "14B parámetros",
            Keywords = "qwen general razonamiento chat"
        },
        new()
        {
            Name = "deepseek-r1:14b",
            Description = "Modelo orientado al razonamiento.",
            Parameters = "14B parámetros",
            Keywords = "deepseek razonamiento lógica"
        },
        new()
        {
            Name = "phi4:14b",
            Description = "Modelo generalista con capacidades de razonamiento.",
            Parameters = "14B parámetros",
            Keywords = "phi microsoft razonamiento"
        },
        new()
        {
            Name = "mistral-nemo:12b",
            Description = "Modelo generalista para conversación.",
            Parameters = "12B parámetros",
            Keywords = "mistral nemo chat"
        },
        new()
        {
            Name = "llama3.1:8b",
            Description = "Modelo generalista de Meta.",
            Parameters = "8B parámetros",
            Keywords = "llama meta chat"
        },
        new()
        {
            Name = "gemma2:9b",
            Description = "Modelo generalista de Google.",
            Parameters = "9B parámetros",
            Keywords = "gemma google"
        },
        new()
        {
            Name = "llava:13b",
            Description = "Modelo multimodal capaz de analizar imágenes.",
            Parameters = "13B parámetros",
            Keywords = "llava vision imagen multimodal"
        }
    ];

    public async Task<IReadOnlyList<ModelSuggestion>> GetSuggestionsAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        await LoadCatalogAsync(cancellationToken);

        string search = query.Trim();

        return _remoteModels
            .Concat(_localModels)
            .GroupBy(model => model.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Where(model =>
                model.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                model.Description.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                model.Parameters.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                model.Keywords.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(model =>
                model.Name.StartsWith(search, StringComparison.OrdinalIgnoreCase))
            .Take(30)
            .ToList();
    }

    private static string GetCapabilityStatus(
    List<string>? capabilities,
    string capability)
{
    if (capabilities == null)
        return "Sin verificar";

    return capabilities.Contains(
        capability,
        StringComparer.OrdinalIgnoreCase
    )
        ? "Compatible"
        : "No compatible";
}

    private async Task LoadCatalogAsync(CancellationToken cancellationToken)
    {
        if (_catalogLoaded)
            return;

        await _loadLock.WaitAsync(cancellationToken);

        try
        {
            if (_catalogLoaded)
                return;

            var response = await _httpClient.GetFromJsonAsync<CatalogResponse>(
                "api/models",
                cancellationToken
            );

            if (response?.Models is null)
                return;

            var models = new List<ModelSuggestion>();

            foreach (var model in response.Models)
            {
                if (model.Cloud || string.IsNullOrWhiteSpace(model.Name))
                    continue;

                foreach (string size in model.Sizes ?? [])
                {
                    if (string.IsNullOrWhiteSpace(size))
                        continue;

                    models.Add(new ModelSuggestion
{
    Name = $"{model.Name}:{size}",
    Description = model.Description ?? "Modelo disponible en Ollama.",
    Parameters = $"{size.ToUpperInvariant()} parámetros",
    Keywords = string.Join(" ", model.Capabilities ?? []),

    // Capacidades detectadas en el catálogo
    WebSearchCapability = GetCapabilityStatus(
        model.Capabilities,
        "tools"
    ),

    VisionCapability = GetCapabilityStatus(
        model.Capabilities,
        "vision"
    ),

    // El catálogo todavía no nos permite confirmar estas funciones.
    ImageGenerationCapability = "Sin verificar",
    ImageEditingCapability = "Sin verificar"
});
                }
            }

            _remoteModels = models;
            _catalogLoaded = true;
        }
        catch (HttpRequestException)
        {
            // Se utilizará el catálogo local como respaldo.
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Tiempo de espera agotado: se utilizará el catálogo local.
        }
        finally
        {
            _loadLock.Release();
        }
    }

    private class CatalogResponse
    {
        [JsonPropertyName("models")]
        public List<CatalogModel>? Models { get; set; }
    }

    private class CatalogModel
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("sizes")]
        public List<string>? Sizes { get; set; }

        [JsonPropertyName("capabilities")]
        public List<string>? Capabilities { get; set; }

        [JsonPropertyName("cloud")]
        public bool Cloud { get; set; }
    }
}
