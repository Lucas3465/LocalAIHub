
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using LocalAIHub.Services;
using System.Collections.Generic;
using System.Linq;
using LocalAIHub.Models;
namespace LocalAIHub.Windows;

public partial class DownloadModelWindow : Window
{
    private readonly OllamaService _ollamaService;
    private CancellationTokenSource? _cancellationTokenSource;
    private bool _isDownloading;
    private readonly ModelCatalogService _modelCatalogService = new();
    private bool _isSelectingSuggestion;
    private CancellationTokenSource? _suggestionCancellationTokenSource;
    private readonly ModelCompatibilityService _compatibilityService;

    public DownloadModelWindow(ModelCompatibilityService compatibilityService)
    {
        InitializeComponent();

        _compatibilityService = compatibilityService;


        _ollamaService = new OllamaService();

        StartDownloadButton.Click += StartDownloadButton_Click;
        CancelDownloadButton.Click += CancelDownloadButton_Click;
    }

    private async void StartDownloadButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        string modelName = ModelNameInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(modelName))
        {
            MessageBox.Show(
                "Ingresá el nombre del modelo que querés descargar.",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            ModelNameInput.Focus();
            return;
        }

        if (_isDownloading)
            return;

        _isDownloading = true;
        _cancellationTokenSource = new CancellationTokenSource();

        StartDownloadButton.IsEnabled = false;
        ModelNameInput.IsEnabled = false;
        CancelDownloadButton.Content = "Cancelar descarga";

        DownloadProgressBar.Value = 0;
        ProgressPercentageText.Text = "0%";
        DownloadStatusText.Text = "Preparando descarga...";
        DownloadDetailsText.Text = "Esperando datos de Ollama...";

        try
        {
            var progress = new Progress<OllamaPullProgress>(UpdateProgress);

            await _ollamaService.PullModelAsync(
                modelName,
                progress,
                _cancellationTokenSource.Token
            );

            DownloadProgressBar.Value = 100;
            ProgressPercentageText.Text = "100%";
            DownloadStatusText.Text = "¡Descarga completada!";
            
            MessageBox.Show(
                $"El modelo {modelName} se descargó correctamente.",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );

            DialogResult = true;
        }
        catch (OperationCanceledException)
        {
            DownloadStatusText.Text = "Descarga cancelada.";
            DownloadDetailsText.Text = "La operación fue interrumpida.";

            DownloadProgressBar.Value = 0;
            ProgressPercentageText.Text = "0%";
        }
        catch (Exception ex)
        {
            DownloadStatusText.Text = "Error durante la descarga.";

            MessageBox.Show(
                $"No se pudo descargar el modelo:\n\n{ex.Message}",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
        finally
{
    _isDownloading = false;

    _cancellationTokenSource?.Dispose();
    _cancellationTokenSource = null;

    StartDownloadButton.IsEnabled = true;
    ModelNameInput.IsEnabled = true;

    CancelDownloadButton.IsEnabled = true;
    CancelDownloadButton.Content = "Cerrar";
}
    }

    private void UpdateProgress(OllamaPullProgress progress)
    {
        DownloadStatusText.Text = progress.Status;

        if (progress.Total > 0)
        {
            double percentage =
                progress.Completed * 100d / progress.Total;

            DownloadProgressBar.Value = Math.Clamp(
                percentage,
                0,
                100
            );

            ProgressPercentageText.Text =
                $"{percentage:0.0}%";

            DownloadDetailsText.Text =
                $"{FormatBytes(progress.Completed)} / {FormatBytes(progress.Total)}";
        }
        else
        {
            DownloadDetailsText.Text = "Procesando...";
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };

        double size = bytes;
        int order = 0;

        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }

        return $"{size:0.00} {sizes[order]}";
    }

    private void CancelDownloadButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_isDownloading)
        {
            _cancellationTokenSource?.Cancel();

            DownloadStatusText.Text = "Cancelando descarga...";
            CancelDownloadButton.IsEnabled = false;

            return;
        }

        Close();
    }
    

private async void ModelNameInput_TextChanged(
    object sender,
    System.Windows.Controls.TextChangedEventArgs e)
{
    if (_isSelectingSuggestion)
        return;

    _suggestionCancellationTokenSource?.Cancel();
    _suggestionCancellationTokenSource?.Dispose();

    var cancellationTokenSource = new CancellationTokenSource();
    _suggestionCancellationTokenSource = cancellationTokenSource;

    string query = ModelNameInput.Text.Trim();

    if (string.IsNullOrWhiteSpace(query))
    {
        ModelSuggestionsPopup.IsOpen = false;
        return;
    }

    try
    {
        await Task.Delay(300, cancellationTokenSource.Token);

        var suggestions = await _modelCatalogService.GetSuggestionsAsync(
            query,
            cancellationTokenSource.Token
        );

        if (cancellationTokenSource != _suggestionCancellationTokenSource)
            return;

        // Obtener una única lectura del hardware para toda la búsqueda.
var hardwareSnapshot =
    await _compatibilityService.GetHardwareSnapshotAsync(
        cancellationTokenSource.Token
    );

if (cancellationTokenSource != _suggestionCancellationTokenSource)
    return;

// Evaluar todos los modelos utilizando la misma lectura.
foreach (var suggestion in suggestions)
{
    cancellationTokenSource.Token.ThrowIfCancellationRequested();

    var recommendation = await _compatibilityService.EvaluateAsync(
        suggestion,
        hardwareSnapshot,
        cancellationTokenSource.Token
    );

    suggestion.Compatibility = recommendation.Compatibility;
    suggestion.CompatibilityReason = recommendation.CompatibilityReason;
    suggestion.PerformanceEstimate = recommendation.PerformanceEstimate;

    suggestion.EstimatedRamText =
        recommendation.EstimatedRamBytes > 0
            ? $"{recommendation.EstimatedRamBytes / 1024d / 1024d / 1024d:0.0} GB"
            : "Sin estimar";

    suggestion.EstimatedVramText =
        recommendation.EstimatedVramBytes > 0
            ? $"{recommendation.EstimatedVramBytes / 1024d / 1024d / 1024d:0.0} GB"
            : "Sin estimar";
}

        ModelSuggestionsList.ItemsSource = suggestions;
        ModelSuggestionsPopup.IsOpen = suggestions.Count > 0;
    }
    catch (OperationCanceledException)
    {
        // Se canceló porque el usuario siguió escribiendo.
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Error al evaluar modelos: {ex.Message}"
        );

        if (cancellationTokenSource == _suggestionCancellationTokenSource)
        {
            ModelSuggestionsPopup.IsOpen = false;
            ModelSuggestionsList.ItemsSource = null;
        }
    }
    finally
    {
        if (cancellationTokenSource == _suggestionCancellationTokenSource)
        {
            _suggestionCancellationTokenSource = null;
            cancellationTokenSource.Dispose();
        }
    }
}



private void ModelSuggestionsList_SelectionChanged(
    object sender,
    System.Windows.Controls.SelectionChangedEventArgs e)
{
    if (ModelSuggestionsList.SelectedItem is not ModelSuggestion selected)
        return;

    _isSelectingSuggestion = true;
    _suggestionCancellationTokenSource?.Cancel();

    ModelNameInput.Text = selected.Name;
    ModelNameInput.CaretIndex = ModelNameInput.Text.Length;

    ModelSuggestionsPopup.IsOpen = false;
    ModelSuggestionsList.SelectedItem = null;

    _isSelectingSuggestion = false;
}
}
