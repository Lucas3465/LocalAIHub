
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using LocalAIHub.Models;

namespace LocalAIHub.Services;

public class SettingsService
{
    private readonly string _settingsDirectory;
    private readonly string _settingsFilePath;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public SettingsService()
    {
        _settingsDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData
            ),
            "LocalAIHub"
        );

        _settingsFilePath = Path.Combine(
            _settingsDirectory,
            "settings.json"
        );
    }

    public async Task<AppSettings> LoadAsync()
    {
        if (!File.Exists(_settingsFilePath))
            return new AppSettings();

        string json = await File.ReadAllTextAsync(_settingsFilePath);

        AppSettings settings =
            JsonSerializer.Deserialize<AppSettings>(
                json,
                _jsonOptions
            ) ?? new AppSettings();

        // Recuperar la clave cifrada.
        if (!string.IsNullOrWhiteSpace(settings.TavilyApiKeyProtected))
        {
            settings.TavilyApiKey = UnprotectApiKey(
                settings.TavilyApiKeyProtected
            );
        }
        else
        {
            // Migración de versiones anteriores que guardaban
            // TavilyApiKey directamente en texto plano.
            using JsonDocument document = JsonDocument.Parse(json);

            if (document.RootElement.TryGetProperty(
                "TavilyApiKey",
                out JsonElement legacyKey))
            {
                settings.TavilyApiKey =
                    legacyKey.GetString() ?? "";
            }
        }

        return settings;
    }

    public async Task SaveAsync(AppSettings settings)
    {
        Directory.CreateDirectory(_settingsDirectory);

        // Cifrar antes de serializar.
        settings.TavilyApiKeyProtected = ProtectApiKey(
            settings.TavilyApiKey
        );

        string json = JsonSerializer.Serialize(
            settings,
            _jsonOptions
        );

        string temporaryPath = _settingsFilePath + ".tmp";

        await File.WriteAllTextAsync(
            temporaryPath,
            json
        );

        File.Move(
            temporaryPath,
            _settingsFilePath,
            true
        );
    }

    private static string ProtectApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return "";

        byte[] plainBytes = Encoding.UTF8.GetBytes(apiKey);

        byte[] encryptedBytes = ProtectedData.Protect(
            plainBytes,
            null,
            DataProtectionScope.CurrentUser
        );

        return Convert.ToBase64String(encryptedBytes);
    }

    private static string UnprotectApiKey(string encryptedKey)
    {
        if (string.IsNullOrWhiteSpace(encryptedKey))
            return "";

        try
        {
            byte[] encryptedBytes =
                Convert.FromBase64String(encryptedKey);

            byte[] decryptedBytes = ProtectedData.Unprotect(
                encryptedBytes,
                null,
                DataProtectionScope.CurrentUser
            );

            return Encoding.UTF8.GetString(decryptedBytes);
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException(
                "No se pudo descifrar la API Key de Tavily. " +
                "La clave pudo haberse guardado desde otra cuenta " +
                "de Windows o los datos cifrados están dañados."
            );
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "El formato de la API Key cifrada de Tavily no es válido."
            );
        }
    }
}
