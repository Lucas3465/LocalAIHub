
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace LocalAIHub.ViewModels;

public class ModelCardViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isRunning;
    private bool _isLoading;
    private string _loadingText = "";

    public string Name { get; set; } = "";

    public string SizeText { get; set; } = "";

    public string VramText { get; set; } = "";

    // METADATOS DEL MODELO
public string FamilyText { get; set; } = "Familia: No disponible";

public string ParametersText { get; set; } = "Parámetros: No disponibles";

public string QuantizationText { get; set; } = "Cuantización: No disponible";

public string ContextText { get; set; } = "Contexto: No disponible";

public string FormatText { get; set; } = "Formato: No disponible";

// Capacidades del modelo
public string WebSearchCapability { get; set; } = "Sin verificar";

public string VisionCapability { get; set; } = "Sin verificar";

public string ImageGenerationCapability { get; set; } = "Sin verificar";

public string ImageEditingCapability { get; set; } = "Sin verificar";

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value)
                return;

            _isRunning = value;
            OnPropertyChanged();
            NotifyVisualProperties();
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value)
                return;

            _isLoading = value;
            OnPropertyChanged();
            NotifyVisualProperties();
        }
    }

    public string LoadingText
    {
        get => _loadingText;
        set
        {
            if (_loadingText == value)
                return;

            _loadingText = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public string StatusText =>
        IsLoading
            ? LoadingText
            : IsRunning ? "EN EJECUCIÓN" : "DETENIDO";

    public Brush StatusBackground =>
        IsLoading
            ? Brushes.DarkOrange
            : IsRunning
                ? Brushes.DarkGreen
                : new SolidColorBrush(Color.FromRgb(48, 48, 71));

    public Brush StatusForeground =>
        IsLoading
            ? Brushes.White
            : IsRunning
                ? Brushes.LightGreen
                : new SolidColorBrush(Color.FromRgb(184, 168, 255));

    public Visibility StartVisibility =>
        !IsRunning && !IsLoading
            ? Visibility.Visible
            : Visibility.Collapsed;

    public Visibility StopVisibility =>
        IsRunning && !IsLoading
            ? Visibility.Visible
            : Visibility.Collapsed;

    private void NotifyVisualProperties()
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(StatusBackground));
        OnPropertyChanged(nameof(StatusForeground));
        OnPropertyChanged(nameof(StartVisibility));
        OnPropertyChanged(nameof(StopVisibility));
    }

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}
