
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LocalAIHub.Models;
using System.Text;
using System.Text.Json;
using System.Windows;
namespace LocalAIHub.Services;

public class OllamaService : IOllamaChatClient
{
    private readonly HttpClient _httpClient;

    public OllamaService()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:11434/"),
            Timeout = TimeSpan.FromMinutes(5)
        };
    }

    // Comprueba si Ollama está disponible
    public async Task<bool> IsConnectedAsync()
    {
        try
        {
            using var response = await _httpClient.GetAsync("");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    // Obtiene los modelos instalados
    public async Task<List<OllamaModel>> GetModelsAsync()
    {
        var response = await _httpClient.GetFromJsonAsync<OllamaTagsResponse>("api/tags");

        return response?.Models ?? new List<OllamaModel>();
    }

    // Obtiene los modelos actualmente cargados en memoria
    public async Task<List<OllamaRunningModel>> GetRunningModelsAsync()
    {
        var response = await _httpClient.GetFromJsonAsync<OllamaPsResponse>("api/ps");

        return response?.Models ?? new List<OllamaRunningModel>();

    }

public async Task<OllamaModelDetails> GetModelDetailsAsync(
    string modelName,
    CancellationToken cancellationToken = default)
{
    using var response = await _httpClient.PostAsJsonAsync(
        "api/show",
        new
        {
            model = modelName,
            verbose = false
        },
        cancellationToken
    );

    response.EnsureSuccessStatusCode();

    var details = await response.Content
        .ReadFromJsonAsync<OllamaModelDetails>(
            cancellationToken: cancellationToken
        );

    return details ?? throw new InvalidOperationException(
        "Ollama no devolvió información del modelo."
    );
}

    public async Task StartModelAsync(string modelName)
{
    var response = await _httpClient.PostAsJsonAsync(
        "api/generate",
        new
        {
            model = modelName,
            prompt = "",
            stream = false,
            keep_alive = "5m"
        }
    );

    response.EnsureSuccessStatusCode();
}

public async Task StopModelAsync(string modelName)
{
    var response = await _httpClient.PostAsJsonAsync(
        "api/generate",
        new
        {
            model = modelName,
            keep_alive = 0
        }
    );

    response.EnsureSuccessStatusCode();

}
public async Task DeleteModelAsync(string modelName)
{
    var response = await _httpClient.PostAsJsonAsync(
        "api/delete",
        new
        {
            name = modelName
        }
    );

    response.EnsureSuccessStatusCode();
}

public async Task PullModelAsync(
    string modelName,
    IProgress<OllamaPullProgress>? progress = null,
    CancellationToken cancellationToken = default)
{
    using var request = new HttpRequestMessage(
        HttpMethod.Post,
        "api/pull"
    )
    {
        Content = JsonContent.Create(new
        {
            name = modelName,
            stream = true
        })
    };

    using var response = await _httpClient.SendAsync(
        request,
        HttpCompletionOption.ResponseHeadersRead,
        cancellationToken
    );

    response.EnsureSuccessStatusCode();

    await using var stream = await response.Content.ReadAsStreamAsync(
        cancellationToken
    );

    using var reader = new StreamReader(stream);

    while (await reader.ReadLineAsync(cancellationToken) is string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            continue;

        using var document = System.Text.Json.JsonDocument.Parse(line);
        var root = document.RootElement;

        if (root.TryGetProperty("error", out var error))
        {
            throw new InvalidOperationException(error.GetString());
        }

        string status = root.TryGetProperty("status", out var statusElement)
            ? statusElement.GetString() ?? "Descargando..."
            : "Descargando...";

        long total = root.TryGetProperty("total", out var totalElement)
            ? totalElement.GetInt64()
            : 0;

        long completed = root.TryGetProperty("completed", out var completedElement)
            ? completedElement.GetInt64()
            : 0;

        progress?.Report(new OllamaPullProgress
        {
            Status = status,
            Total = total,
            Completed = completed
        });
    }
}




public async Task<string> SendMessageAsync(
    string modelName,
    List<OllamaChatMessage> messages,
    CancellationToken cancellationToken = default)
{
    ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
    ArgumentNullException.ThrowIfNull(messages);

    using var response = await _httpClient.PostAsJsonAsync(
        "api/chat",
        new
        {
            model = modelName,
            messages = messages,
            stream = false
        },
        cancellationToken
    );

    response.EnsureSuccessStatusCode();

    var result = await response.Content
        .ReadFromJsonAsync<OllamaChatResponse>(
            cancellationToken: cancellationToken
        );

    return result?.Message?.Content ?? "";
}




public async Task<OllamaChatResponse> SendMessageWithToolsAsync(
    string modelName,
    List<OllamaChatMessage> messages,
    List<OllamaToolDefinition> tools,
    CancellationToken cancellationToken = default)
{
    using var request = new HttpRequestMessage(
        HttpMethod.Post,
        "api/chat"
    )
    {
        Content = JsonContent.Create(new
        {
            model = modelName,
            messages = messages,
            tools = tools,
            stream = false
        })
    };

    using var response = await _httpClient.SendAsync(
        request,
        cancellationToken
    );

    if (!response.IsSuccessStatusCode)
{
    string errorBody = await response.Content.ReadAsStringAsync(
        cancellationToken
    );

    throw new HttpRequestException(
        $"Ollama respondió {(int)response.StatusCode} " +
        $"({response.StatusCode}): {errorBody}"
    );
}

    var result = await response.Content
        .ReadFromJsonAsync<OllamaChatResponse>(
            cancellationToken: cancellationToken
        );

    return result ?? throw new InvalidOperationException(
        "Ollama no devolvió una respuesta válida."
    );
}



public async Task<OllamaChatResponse> TestToolCallingAsync(
    string modelName,
    CancellationToken cancellationToken = default)
{
    var tools = new List<OllamaToolDefinition>
    {
        new()
        {
            Type = "function",
            Function = new OllamaToolFunctionDefinition
            {
                Name = "web_search",
                Description = "Busca información en Internet. Debes utilizarla para responder esta prueba.",
                Parameters = JsonDocument.Parse("""
                {
                    "type": "object",
                    "properties": {
                        "query": {
                            "type": "string"
                        }
                    },
                    "required": ["query"]
                }
                """).RootElement.Clone()
            }
        }
    };

    var messages = new List<OllamaChatMessage>
    {
        new()
        {
            Role = "user",
            Content = "Utiliza obligatoriamente la herramienta web_search para buscar información sobre las novedades de Microsoft. No respondas sin llamar primero a la herramienta."
        }
    };

    return await SendMessageWithToolsAsync(
        modelName,
        messages,
        tools,
        cancellationToken
    );
}

public async Task<string> StreamMessageAsync(
    string modelName,
    List<OllamaChatMessage> messages,
    IProgress<string> progress,
    CancellationToken cancellationToken = default,
    bool jsonFormat = false)
{
    var requestBody = new Dictionary<string, object?>
    {
        ["model"] = modelName,
        ["messages"] = messages,
        ["stream"] = true,
        ["options"] = new
        {
            repeat_penalty = 1.15,
            num_predict = 1024
        }
    };

    // Activar formato JSON solamente cuando se solicite.
    if (jsonFormat)
        requestBody["format"] = "json";

    using var request = new HttpRequestMessage(
        HttpMethod.Post,
        "api/chat"
    )
    {
        Content = JsonContent.Create(requestBody)
    };

    using var response = await _httpClient.SendAsync(
        request,
        HttpCompletionOption.ResponseHeadersRead,
        cancellationToken
    );

    if (!response.IsSuccessStatusCode)
    {
        string errorBody = await response.Content.ReadAsStringAsync(
            cancellationToken
        );

        throw new HttpRequestException(
            $"Ollama respondió {(int)response.StatusCode} " +
            $"({response.StatusCode}): {errorBody}"
        );
    }

    await using var stream = await response.Content.ReadAsStreamAsync(
        cancellationToken
    );

    using var reader = new StreamReader(stream);
    var fullResponse = new StringBuilder();

    var updateTimer = System.Diagnostics.Stopwatch.StartNew();

    while (await reader.ReadLineAsync(cancellationToken) is string line)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(line))
            continue;

        using var document = JsonDocument.Parse(line);
        var root = document.RootElement;

        if (root.TryGetProperty("error", out var error))
        {
            throw new InvalidOperationException(error.GetString());
        }

        if (root.TryGetProperty("message", out var messageElement) &&
            messageElement.TryGetProperty("content", out var contentElement))
        {
            string fragment = contentElement.GetString() ?? "";

            if (!string.IsNullOrEmpty(fragment))
            {
                fullResponse.Append(fragment);

                if (updateTimer.ElapsedMilliseconds >= 100)
                {
                    progress.Report(fullResponse.ToString());
                    updateTimer.Restart();
                }
            }
        }

        if (root.TryGetProperty("done", out var doneElement) &&
    doneElement.GetBoolean())
{
    string? doneReason = null;

    if (root.TryGetProperty("done_reason", out var reasonElement))
    {
        doneReason = reasonElement.GetString();
    }

    System.Diagnostics.Debug.WriteLine(
        $"[OLLAMA] Motivo de finalización: {doneReason ?? "No informado"}"
    );

    break;
}
    }

    cancellationToken.ThrowIfCancellationRequested();

    System.Diagnostics.Debug.WriteLine(
    $"[OLLAMA] Longitud de respuesta: {fullResponse.Length} caracteres"
);

    string finalResponse = fullResponse.ToString();

    progress.Report(finalResponse);

    return finalResponse;
}




}

public class OllamaTagsResponse
{
    [JsonPropertyName("models")]
    public List<OllamaModel> Models { get; set; } = new();
}

public class OllamaModel
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("modified_at")]
    public string ModifiedAt { get; set; } = "";
}

public class OllamaPsResponse
{
    [JsonPropertyName("models")]
    public List<OllamaRunningModel> Models { get; set; } = new();
}

public class OllamaRunningModel
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("size_vram")]
    public long SizeVram { get; set; }
}


public class OllamaChatMessage
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("role")]
    public string Role { get; set; } = "";

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";

    [JsonPropertyName("images")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Images { get; set; }

    [JsonPropertyName("tool_calls")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<OllamaToolCall>? ToolCalls { get; set; }

    [JsonPropertyName("tool_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ToolName { get; set; }
}

public class OllamaToolCall
{
    [JsonPropertyName("function")]
    public OllamaToolCallFunction Function { get; set; } = new();
}

public class OllamaToolCallFunction
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("arguments")]
    public JsonElement Arguments { get; set; }
}


public class OllamaToolDefinition
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";

    [JsonPropertyName("function")]
    public OllamaToolFunctionDefinition Function { get; set; } = new();
}

public class OllamaToolFunctionDefinition
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("parameters")]
    public JsonElement Parameters { get; set; }
}



public class OllamaChatResponse
{
    [JsonPropertyName("message")]
    public OllamaChatMessage? Message { get; set; }
}

public class OllamaPullProgress
{
    public string Status { get; set; } = "";

    public long Total { get; set; }

    public long Completed { get; set; }
}

