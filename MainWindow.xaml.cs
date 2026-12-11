using System.Windows.Media;
using System.Windows;
using LocalAIHub.Services;
using LocalAIHub.Windows;
using LocalAIHub.ViewModels;
using System.Windows.Threading;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using LocalAIHub.Models;
using Microsoft.Win32;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using LocalAIHub.Services.SearchProviders;
using LocalAIHub.Models.Search;
namespace LocalAIHub;

public partial class MainWindow : Window
{


private const int WM_NCLBUTTONDOWN = 0x00A1;
private const int HTCAPTION = 0x0002;

private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
private const uint SWP_NOZORDER = 0x0004;
private const uint SWP_NOACTIVATE = 0x0010;
private const uint SWP_NOOWNERZORDER = 0x0200;

private readonly SettingsService _settingsService = new();
private AppSettings _appSettings = new();

private readonly ThemeService _themeService = new();

[StructLayout(LayoutKind.Sequential)]
private struct RECT
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}

[StructLayout(LayoutKind.Sequential)]
private struct POINT
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
private struct MONITORINFO
{
    public int cbSize;
    public RECT rcMonitor;
    public RECT rcWork;
    public uint dwFlags;
}

[DllImport("user32.dll")]
private static extern IntPtr MonitorFromWindow(
    IntPtr hwnd,
    uint dwFlags
);

[DllImport("user32.dll", CharSet = CharSet.Auto)]
private static extern bool GetMonitorInfo(
    IntPtr hMonitor,
    ref MONITORINFO lpmi
);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool GetWindowRect(
    IntPtr hWnd,
    out RECT lpRect
);

[DllImport("user32.dll", SetLastError = true)]
private static extern bool SetWindowPos(
    IntPtr hWnd,
    IntPtr hWndInsertAfter,
    int X,
    int Y,
    int cx,
    int cy,
    uint uFlags
);

[DllImport("user32.dll")]
private static extern bool ReleaseCapture();

[DllImport("user32.dll", SetLastError = true)]
private static extern bool GetCursorPos(out POINT lpPoint);

[DllImport("user32.dll")]
private static extern IntPtr SendMessage(
    IntPtr hWnd,
    int Msg,
    IntPtr wParam,
    IntPtr lParam
);


   
private async void ConversationsNavButton_Click(object sender, RoutedEventArgs e)
{
    try
    {
        DashboardView.Visibility = Visibility.Collapsed;
ModelsView.Visibility = Visibility.Collapsed;
SettingsView.Visibility = Visibility.Collapsed;

ConversationsView.Visibility = Visibility.Visible;

        var conversationsService = new ConversationsService();

        var conversations = await conversationsService.GetAllAsync();

        ConversationsItemsControl.ItemsSource = conversations;
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"Error al cargar las conversaciones:\n\n{ex}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}


private void NewConversationButton_Click(object sender, RoutedEventArgs e)
{
    ChatModelButton_Click(sender, e);
}
    private readonly OllamaService _ollamaService;
    private readonly HardwareDetectionService _hardwareDetectionService;
    private readonly DispatcherTimer _memoryRefreshTimer;
    
    private readonly GpuMonitoringService _gpuMonitoringService;
    private readonly DispatcherTimer _gpuRefreshTimer;

    private readonly ObservableCollection<GpuMonitorViewModel> _gpuMonitors = [];
    private readonly ObservableCollection<ModelCardViewModel> _modelCards = [];

    private bool _isGpuRefreshing;
    private bool _gpuSensorDiagnosticWritten;


    private bool _isWindowAnimating;
    private bool _isWindowMaximized;
    private bool _hasRestoreWindowRect;

    private RECT _restoreWindowRect;


   public MainWindow()
{
    InitializeComponent();


   SearchProviderComboBox.SelectionChanged += SearchProviderComboBox_SelectionChanged;
   TestTavilyConnectionButton.Click += TestTavilyConnectionButton_Click;
    ChooseProfileImageButton.Click += ChooseProfileImageButton_Click;
    SaveProfileButton.Click += SaveProfileButton_Click;
    _ollamaService = new OllamaService();
    _hardwareDetectionService = new HardwareDetectionService();
    _gpuMonitoringService = new GpuMonitoringService();
    GpuMonitorsItemsControl.ItemsSource = _gpuMonitors;
    ModelsItemsControl.ItemsSource = _modelCards;
    DashboardModelsItemsControl.ItemsSource = _modelCards;
    SaveThemeButton.Click += SaveThemeButton_Click;
    SaveTavilyKeyButton.Click += SaveTavilyKeyButton_Click;

    _memoryRefreshTimer = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(2)
    };

    _memoryRefreshTimer.Tick += (_, _) => UpdateAvailableMemory();

    _gpuRefreshTimer = new DispatcherTimer
    {
        Interval = TimeSpan.FromSeconds(2)
    };

    _gpuRefreshTimer.Tick += GpuRefreshTimer_Tick;

    Loaded += MainWindow_Loaded;
    Closed += MainWindow_Closed;
}




   private async void MainWindow_Loaded(
    object sender,
    RoutedEventArgs e)
{
    try
    {
        // Cargar configuración guardada.
        _appSettings = await _settingsService.LoadAsync();
        TavilyApiKeyInput.Password = _appSettings.TavilyApiKey;
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo cargar la configuración:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Warning
        );

        _appSettings = new AppSettings();
    }


    
// Cargar configuración del proveedor de búsqueda.
SearchProviderComboBox.SelectedIndex =
    string.Equals(
        _appSettings.SearchProvider,
        "Tavily",
        StringComparison.OrdinalIgnoreCase
    ) ? 1 : 0;

    UpdateSearchProviderPanels();

// Cargar dirección de SearXNG.
SearXNGInstanceUrlInput.Text =
    _appSettings.SearXNGInstanceUrl ?? "";

    ApplyProfileSettings();
    _themeService.Apply(this, _appSettings.Theme);

    DarkThemeRadio.IsChecked =
    !string.Equals(
        _appSettings.Theme,
        "Light",
        StringComparison.OrdinalIgnoreCase
    );

LightThemeRadio.IsChecked =
    string.Equals(
        _appSettings.Theme,
        "Light",
        StringComparison.OrdinalIgnoreCase
    );
    // Inicializar hardware y dashboard.
    await UpdateHardwareInfoAsync();
    await UpdateDashboardAsync();

    UpdateAvailableMemory();

    _memoryRefreshTimer.Start();
    _gpuRefreshTimer.Start();
}

private async Task UpdateHardwareInfoAsync()
{
    try
    {
        var hardware = await Task.Run(
            () => _hardwareDetectionService.DetectHardware()
        );

        // PROCESADOR
        CpuHardwareText.Text = hardware.CpuName;

        CpuDetailsText.Text =
            $"{hardware.CpuCores} núcleos · {hardware.CpuThreads} hilos";

        // MEMORIA RAM
        RamHardwareText.Text = hardware.TotalRamText;

        RamDetailsText.Text =
            $"{hardware.AvailableRamText} disponibles";
    }
    catch (Exception ex)
    {
        CpuHardwareText.Text = "No disponible";
        CpuDetailsText.Text = ex.Message;

        RamHardwareText.Text = "--";
        RamDetailsText.Text = "No se pudo consultar la memoria.";
    }
}
private void UpdateAvailableMemory()
{
    try
    {
        var memory = _hardwareDetectionService.GetMemoryInfo();

        double availableRam =
            memory.AvailableBytes / 1024d / 1024d / 1024d;

        RamDetailsText.Text =
            $"{availableRam:0.0} GB disponibles";
    }
    catch
    {
        RamDetailsText.Text = "No disponible";
    }
}

private async void GpuRefreshTimer_Tick(object? sender, EventArgs e)
{
    if (_isGpuRefreshing)
        return;

    _isGpuRefreshing = true;

    try
    {
        var readings = await Task.Run(
            () => _gpuMonitoringService.GetGpuSensors()
        );

        // DIAGNÓSTICO TEMPORAL DE SENSORES GPU
if (!_gpuSensorDiagnosticWritten)
{
    var diagnosticLines = readings.Select(sensor =>
        $"{sensor.GpuName} | {sensor.SensorType} | " +
        $"{sensor.SensorName} | " +
        $"{sensor.Value?.ToString("0.00") ?? "Sin lectura"}"
    );

    string diagnosticPath = System.IO.Path.Combine(
        AppContext.BaseDirectory,
        "gpu-sensors-debug.txt"
    );

    System.IO.File.WriteAllLines(
        diagnosticPath,
        diagnosticLines
    );

    _gpuSensorDiagnosticWritten = true;
}

        var groupedReadings = readings
            .Where(sensor => sensor.Value.HasValue)
            .GroupBy(sensor => sensor.GpuName)
            .ToList();

        var detectedNames = groupedReadings
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (int i = _gpuMonitors.Count - 1; i >= 0; i--)
        {
            if (!detectedNames.Contains(_gpuMonitors[i].GpuName))
                _gpuMonitors.RemoveAt(i);
        }

        foreach (var group in groupedReadings)
        {
            var gpu = _gpuMonitors.FirstOrDefault(
                item => item.GpuName.Equals(
                    group.Key,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            if (gpu == null)
            {
                gpu = new GpuMonitorViewModel
                {
                    GpuName = group.Key
                };

                _gpuMonitors.Add(gpu);
            }

            // USO DE GPU
            var loadSensors = group
                .Where(sensor =>
                    sensor.SensorType == "Load" &&
                    !sensor.SensorName.Contains(
                        "Memory",
                        StringComparison.OrdinalIgnoreCase
                    ))
                .ToList();

            var gpuLoad = loadSensors.FirstOrDefault(
                sensor => sensor.SensorName.Contains(
                    "GPU Core",
                    StringComparison.OrdinalIgnoreCase
                )
            ) ?? loadSensors.FirstOrDefault();

            if (gpuLoad?.Value is float load)
            {
                gpu.GpuLoadPercent = Math.Clamp(load, 0, 100);
                gpu.GpuLoadText = $"{load:0}%";
            }
            else
            {
                gpu.GpuLoadPercent = 0;
                gpu.GpuLoadText = "--";
            }

            // TEMPERATURAS
            var temperatures = group
                .Where(sensor =>
                    sensor.SensorType == "Temperature")
                .ToList();

            gpu.TemperaturesText = temperatures.Count > 0
                ? string.Join(
                    "\n",
                    temperatures.Select(sensor =>
                        $"{sensor.SensorName}: {sensor.Value:0.0} °C"
                    )
                )
                : "Temperaturas no disponibles";

            // MEMORIA GRÁFICA
            
// MEMORIA GRÁFICA (VRAM DEDICADA)
var memorySensors = group
    .Where(sensor =>
        sensor.SensorType == "Data" ||
        sensor.SensorType == "SmallData")
    .ToList();

var memoryUsed = memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "GPU Memory Used",
        StringComparison.OrdinalIgnoreCase
    ));

memoryUsed ??= memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "D3D Dedicated Memory Used",
        StringComparison.OrdinalIgnoreCase
    ));

var memoryFree = memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "GPU Memory Free",
        StringComparison.OrdinalIgnoreCase
    ));

memoryFree ??= memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "D3D Dedicated Memory Free",
        StringComparison.OrdinalIgnoreCase
    ));

var memoryTotal = memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "GPU Memory Total",
        StringComparison.OrdinalIgnoreCase
    ));

memoryTotal ??= memorySensors.FirstOrDefault(sensor =>
    sensor.SensorName.Equals(
        "D3D Dedicated Memory Total",
        StringComparison.OrdinalIgnoreCase
    ));

if (memoryUsed?.Value is float usedMB &&
    memoryFree?.Value is float freeMB)
{
    double usedGB = usedMB / 1024d;
    double freeGB = freeMB / 1024d;

    double totalGB = memoryTotal?.Value is float totalMB
        ? totalMB / 1024d
        : usedGB + freeGB;

    gpu.MemoryUsagePercent = totalGB > 0
        ? Math.Clamp(usedGB / totalGB * 100, 0, 100)
        : 0;

    gpu.MemoryUsedText = $"{usedGB:0.00} GB";

    gpu.MemoryFreeText =
        $"{freeGB:0.00} GB libres · Total: {totalGB:0.00} GB";

    gpu.MemoryUsageText =
        $"{gpu.MemoryUsagePercent:0}%";
}

            else
            {
                gpu.MemoryUsagePercent = 0;
                gpu.MemoryUsedText = "--";
                gpu.MemoryFreeText = "Memoria no disponible";
                gpu.MemoryUsageText = "No disponible";
            }
        }

        if (_gpuMonitors.Count == 0)
{
    _gpuMonitors.Clear();
}
    }
    catch (Exception ex)
{
    System.Diagnostics.Debug.WriteLine(
        $"Error al consultar sensores GPU: {ex.Message}"
    );
}
    finally
    {
        _isGpuRefreshing = false;
    }
}

    private async Task UpdateDashboardAsync()
    {
        try
        {
            bool connected = await _ollamaService.IsConnectedAsync();
            UpdateConnectionStatus(connected);

            if (!connected)
            {
                MessageBox.Show(
                    "No se pudo conectar con Ollama.",
                    "LOCAL AI HUB",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            var models = await _ollamaService.GetModelsAsync();
            var runningModels = await _ollamaService.GetRunningModelsAsync();

                await RefreshModelsViewAsync();


// Actualizar contadores
InstalledModelsCount.Text = models.Count.ToString();
RunningModelsCount.Text = runningModels.Count.ToString();

long totalVram = runningModels.Sum(model => model.SizeVram);

double vramGB = totalVram / (1024d * 1024d * 1024d);

VramUsageText.Text = $"{vramGB:0.0} GB";

            MessageBox.Show(
                $"Conexión con Ollama: Correcta\n\n" +
                $"Modelos instalados: {models.Count}\n" +
                $"Modelos activos: {runningModels.Count}\n\n" +
                string.Join("\n", models.Select(model => model.Name)),
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error al consultar Ollama:\n{ex.Message}",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
            private void UpdateConnectionStatus(bool connected)
{
    if (connected)
    {
        OllamaConnectionText.Text = "Online";
        OllamaConnectionText.Foreground = Brushes.LightGreen;

        OllamaSidebarStatusText.Text = "  Ollama conectado";
        OllamaStatusIndicator.Fill = Brushes.LightGreen;
    }
    else
    {
        OllamaConnectionText.Text = "Offline";
        OllamaConnectionText.Foreground = Brushes.Orange;

        OllamaSidebarStatusText.Text = "  Ollama desconectado";
        OllamaStatusIndicator.Fill = Brushes.Orange;
    }
}


private async Task RefreshModelStatsAsync()
{
    var models = await _ollamaService.GetModelsAsync();
    var runningModels = await _ollamaService.GetRunningModelsAsync();

    await RefreshModelsViewAsync();
    
    InstalledModelsCount.Text = models.Count.ToString();
    RunningModelsCount.Text = runningModels.Count.ToString();

    long totalVram = runningModels.Sum(model => model.SizeVram);

    double vramGB = totalVram / (1024d * 1024d * 1024d);

    VramUsageText.Text = $"{vramGB:0.0} GB";
}

private async void ChatModelButton_Click(object sender, RoutedEventArgs e)
{
    try
    {
        var models = await _ollamaService.GetModelsAsync();

        if (models.Count == 0)
        {
            MessageBox.Show(
                "No hay modelos instalados para iniciar una conversación.",
                "LOCAL AI HUB",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            return;
        }

        string modelName = models[0].Name;

        ChatWindow chatWindow = new ChatWindow(modelName)
        {
            Owner = this
        };

        chatWindow.Show();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo abrir el chat:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}

private void ConversationCard_MouseLeftButtonDown(
    object sender,
    System.Windows.Input.MouseButtonEventArgs e)
{
    if (e.ClickCount != 2)
        return;

    if (sender is not FrameworkElement element ||
        element.DataContext is not Conversation conversation)
        return;

    ChatWindow chatWindow = new ChatWindow(conversation)
    {
        Owner = this
    };

    chatWindow.Show();
}
private void DashboardNavButton_Click(object sender, RoutedEventArgs e)
{
    ModelsView.Visibility = Visibility.Collapsed;
    ConversationsView.Visibility = Visibility.Collapsed;
    SettingsView.Visibility = Visibility.Collapsed;

    DashboardView.Visibility = Visibility.Visible;
}



private async void RenameConversationButton_Click(
    object sender,
    RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.DataContext is not Conversation conversation)
        return;

    var dialog = new RenameConversationWindow(conversation.Title)
    {
        Owner = this
    };

    if (dialog.ShowDialog() != true)
        return;

    try
    {
        var service = new ConversationsService();

        await service.RenameAsync(
            conversation.Id,
            dialog.NewTitle
        );

        ConversationsItemsControl.ItemsSource =
            await service.GetAllAsync();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo renombrar la conversación:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}




private async void DeleteConversationButton_Click(
    object sender,
    RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.DataContext is not Conversation conversation)
        return;

    var dialog = new DeleteConversationWindow(conversation.Title)
    {
        Owner = this
    };

    if (dialog.ShowDialog() != true)
        return;

    try
    {
        var service = new ConversationsService();

        await service.DeleteAsync(conversation.Id);

        ConversationsItemsControl.ItemsSource =
            await service.GetAllAsync();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo eliminar la conversación:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}

private async void ModelsNavButton_Click(object sender, RoutedEventArgs e)
{
    DashboardView.Visibility = Visibility.Collapsed;
    ConversationsView.Visibility = Visibility.Collapsed;
    SettingsView.Visibility = Visibility.Collapsed;

    ModelsView.Visibility = Visibility.Visible;

    await RefreshModelsViewAsync();
}


private async Task RefreshModelsViewAsync()
{
    try
    {
        var models = await _ollamaService.GetModelsAsync();
        var runningModels = await _ollamaService.GetRunningModelsAsync();

        _modelCards.Clear();

        foreach (var model in models)
        {
            var runningModel = runningModels.FirstOrDefault(
                running => running.Name == model.Name
            );

            bool isRunning = runningModel != null;

            double sizeGB = model.Size / (1024d * 1024d * 1024d);

            double vramGB = (runningModel?.SizeVram ?? 0)
                / (1024d * 1024d * 1024d);

            var item = new ModelCardViewModel
            {
                Name = model.Name,

                SizeText = $"Tamaño: {sizeGB:0.00} GB",

                VramText = isRunning
                    ? $"VRAM utilizada: {vramGB:0.00} GB"
                    : "VRAM utilizada: --",

                IsRunning = isRunning
            };

            // CONSULTAR METADATOS REALES DE OLLAMA
            try
            {
                var details = await _ollamaService.GetModelDetailsAsync(
                    model.Name
                );

                item.FamilyText = $"Familia: {details.Details.Family}";
                
                item.ParametersText =
                    !string.IsNullOrWhiteSpace(details.Details.ParameterSize)
                        ? $"Parámetros: {details.Details.ParameterSize}"
                        : details.ParameterCount.HasValue
                            ? $"Parámetros: {details.ParameterCount.Value / 1_000_000_000d:0.##}B"
                            : "Parámetros: No disponibles";

                item.QuantizationText =
                    $"Cuantización: {details.Details.QuantizationLevel}";

                item.ContextText = details.ContextLength.HasValue
                    ? $"Contexto: {details.ContextLength.Value:N0} tokens"
                    : "Contexto: No disponible";

                item.FormatText = $"Formato: {details.Details.Format}";

                // CAPACIDADES DEL MODELO
item.WebSearchCapability = details.SupportsTools
    ? "Compatible"
    : details.Capabilities.Count > 0
        ? "No compatible"
        : "Sin verificar";

item.VisionCapability = details.SupportsVision
    ? "Compatible"
    : details.Capabilities.Count > 0
        ? "No compatible"
        : "Sin verificar";

// Ollama no confirma estas capacidades mediante este campo.
item.ImageGenerationCapability = "Sin verificar";
item.ImageEditingCapability = "Sin verificar";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"No se pudieron obtener los metadatos de {model.Name}: {ex.Message}"
                );
            }

            _modelCards.Add(item);
        }

        

        ModelsEmptyText.Visibility = models.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudieron cargar los modelos:\n\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}



private async void ModelCardStartButton_Click(object sender, RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.DataContext is not ModelCardViewModel model)
        return;

    if (model.IsLoading)
        return;

    try
    {
        model.IsLoading = true;
        model.LoadingText = "INICIANDO MODELO...";

        await _ollamaService.StartModelAsync(model.Name);

        await RefreshModelStatsAsync();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo iniciar {model.Name}:\n\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
    finally
    {
        await RefreshModelsViewAsync();
    }
}


private async void ModelCardStopButton_Click(object sender, RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.DataContext is not ModelCardViewModel model)
        return;

    if (model.IsLoading)
        return;

    try
    {
        model.IsLoading = true;
        model.LoadingText = "DETENIENDO MODELO...";

        await _ollamaService.StopModelAsync(model.Name);

        await RefreshModelStatsAsync();
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo detener {model.Name}:\n\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
    finally
    {
        await RefreshModelsViewAsync();
    }
}

private void ModelCardChatButton_Click(object sender, RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.Tag is not string modelName)
        return;

    ChatWindow chatWindow = new ChatWindow(modelName)
    {
        Owner = this
    };

    chatWindow.Show();
}


private async void ModelCardDeleteButton_Click(object sender, RoutedEventArgs e)
{
    if (sender is not FrameworkElement element ||
        element.DataContext is not ModelCardViewModel model)
        return;

    if (model.IsLoading)
        return;

    var dialog = new DeleteModelWindow(model.Name)
    {
        Owner = this
    };

    if (dialog.ShowDialog() != true)
        return;

    try
    {
        model.IsLoading = true;
        model.LoadingText = "ELIMINANDO MODELO...";

        // Comprobar si el modelo está en ejecución.
        var runningModels = await _ollamaService.GetRunningModelsAsync();

        bool isRunning = runningModels.Any(
            running => running.Name == model.Name
        );

        // Si está activo, primero lo detenemos.
        if (isRunning)
        {
            model.LoadingText = "DETENIENDO MODELO...";
            await _ollamaService.StopModelAsync(model.Name);
        }

        // Eliminar el modelo de Ollama.
        model.LoadingText = "ELIMINANDO MODELO...";
        await _ollamaService.DeleteModelAsync(model.Name);

        await RefreshModelStatsAsync();

        MessageBox.Show(
            $"El modelo {model.Name} se eliminó correctamente.",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo eliminar {model.Name}:\n\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
    finally
    {
        await RefreshModelsViewAsync();
    }
}


private async void DownloadModelButton_Click(object sender, RoutedEventArgs e)
{
    var compatibilityService = new ModelCompatibilityService(
        _hardwareDetectionService,
        _gpuMonitoringService
    );

    var downloadWindow = new DownloadModelWindow(compatibilityService)
    {
        Owner = this
    };

    bool? result = downloadWindow.ShowDialog();

    if (result == true)
    {
        await RefreshModelStatsAsync();
        await RefreshModelsViewAsync();

        MessageBox.Show(
            "La biblioteca de modelos se actualizó correctamente.",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
}
private void MainWindow_Closed(object? sender, EventArgs e)
{
    _memoryRefreshTimer.Stop();
    _gpuRefreshTimer.Stop();

    _gpuMonitoringService.Dispose();
}




private void TitleBar_MouseLeftButtonDown(
    object sender,
    System.Windows.Input.MouseButtonEventArgs e)
{
    if (e.ButtonState != System.Windows.Input.MouseButtonState.Pressed)
        return;

    if (_isWindowAnimating)
        return;

    if (e.ClickCount == 2)
    {
        MaximizeWindow_Click(sender, e);
        return;
    }

    // No iniciar el arrastre desde los botones.
    if (e.OriginalSource is DependencyObject source)
    {
        DependencyObject? current = source;

        while (current != null)
        {
            if (current is System.Windows.Controls.Button)
                return;

            current = VisualTreeHelper.GetParent(current);
        }
    }

    try
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;

        if (_isWindowMaximized && _hasRestoreWindowRect)
        {
            if (!GetWindowRect(handle, out RECT maximizedRect) ||
                !GetCursorPos(out POINT cursor))
                return;

            int maximizedWidth =
                maximizedRect.Right - maximizedRect.Left;

            int restoreWidth =
                _restoreWindowRect.Right - _restoreWindowRect.Left;

            int restoreHeight =
                _restoreWindowRect.Bottom - _restoreWindowRect.Top;

            if (maximizedWidth <= 0 ||
                restoreWidth <= 0 ||
                restoreHeight <= 0)
                return;

            double horizontalRatio = Math.Clamp(
                (cursor.X - maximizedRect.Left) /
                (double)maximizedWidth,
                0,
                1
            );

            int cursorOffsetY = cursor.Y - maximizedRect.Top;

            int newLeft = cursor.X -
                (int)Math.Round(restoreWidth * horizontalRatio);

            int newTop = cursor.Y -
                Math.Clamp(cursorOffsetY, 0, restoreHeight - 1);

            bool restored = SetWindowPos(
                handle,
                IntPtr.Zero,
                newLeft,
                newTop,
                restoreWidth,
                restoreHeight,
                SWP_NOZORDER |
                SWP_NOACTIVATE |
                SWP_NOOWNERZORDER
            );

            if (!restored)
                return;

            _restoreWindowRect = new RECT
            {
                Left = newLeft,
                Top = newTop,
                Right = newLeft + restoreWidth,
                Bottom = newTop + restoreHeight
            };

            _isWindowMaximized = false;
        }

        ReleaseCapture();

        SendMessage(
            handle,
            WM_NCLBUTTONDOWN,
            (IntPtr)HTCAPTION,
            IntPtr.Zero
        );
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Error al mover la ventana: {ex.Message}"
        );
    }
}






private void MinimizeWindow_Click(object sender, RoutedEventArgs e)
{
    WindowState = WindowState.Minimized;
}


private async Task AnimateWindowBoundsAsync(RECT start, RECT end)
{
    IntPtr handle = new WindowInteropHelper(this).Handle;

    const double durationMs = 180;

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    while (stopwatch.Elapsed.TotalMilliseconds < durationMs)
    {
        double progress = Math.Clamp(
            stopwatch.Elapsed.TotalMilliseconds / durationMs,
            0,
            1
        );

        // Ease-out cúbico: comienza rápido y termina suavemente.
        double eased = progress * progress * (3 - 2 * progress);

        int left = (int)Math.Round(
            start.Left + (end.Left - start.Left) * eased
        );

        int top = (int)Math.Round(
            start.Top + (end.Top - start.Top) * eased
        );

        int right = (int)Math.Round(
            start.Right + (end.Right - start.Right) * eased
        );

        int bottom = (int)Math.Round(
            start.Bottom + (end.Bottom - start.Bottom) * eased
        );

        SetWindowPos(
            handle,
            IntPtr.Zero,
            left,
            top,
            right - left,
            bottom - top,
            SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER
        );

        await Task.Delay(16);
    }

    // Asegurar que termine exactamente en las dimensiones finales.
    SetWindowPos(
        handle,
        IntPtr.Zero,
        end.Left,
        end.Top,
        end.Right - end.Left,
        end.Bottom - end.Top,
        SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER
    );
}


private bool TryGetMonitorWorkArea(out RECT workArea)
{
    workArea = default;

    IntPtr handle = new WindowInteropHelper(this).Handle;

    IntPtr monitor = MonitorFromWindow(
        handle,
        MONITOR_DEFAULTTONEAREST
    );

    if (monitor == IntPtr.Zero)
        return false;

    MONITORINFO info = new MONITORINFO
    {
        cbSize = Marshal.SizeOf<MONITORINFO>()
    };

    if (!GetMonitorInfo(monitor, ref info))
        return false;

    workArea = info.rcWork;

    return true;
}


private async void MaximizeWindow_Click(
    object sender,
    RoutedEventArgs e)
{
    if (_isWindowAnimating)
        return;

    IntPtr handle = new WindowInteropHelper(this).Handle;

    if (!GetWindowRect(handle, out RECT currentRect))
        return;

    RECT targetRect;

    if (!_isWindowMaximized)
    {
        // Guardar las dimensiones originales antes de maximizar.
        _restoreWindowRect = currentRect;
        _hasRestoreWindowRect = true;

        if (!TryGetMonitorWorkArea(out targetRect))
            return;
    }
    else
    {
        if (!_hasRestoreWindowRect)
            return;

        targetRect = _restoreWindowRect;
    }

    _isWindowAnimating = true;

    try
    {
        await AnimateWindowBoundsAsync(
            currentRect,
            targetRect
        );

        _isWindowMaximized = !_isWindowMaximized;
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Error en la animación de ventana: {ex.Message}"
        );
    }
    finally
    {
        _isWindowAnimating = false;
    }
}






private void CloseWindow_Click(object sender, RoutedEventArgs e)
{
    Close();
}

private void SettingsNavButton_Click(
    object sender,
    RoutedEventArgs e)
{
    DashboardView.Visibility = Visibility.Collapsed;
    ConversationsView.Visibility = Visibility.Collapsed;
    ModelsView.Visibility = Visibility.Collapsed;
    

    SettingsView.Visibility = Visibility.Visible;
}

private void ApplyProfileSettings()
{
    DeveloperNameInput.Text = _appSettings.DeveloperName;

    SidebarDeveloperNameText.Text = _appSettings.DeveloperName;

    string? imagePath = _appSettings.ProfileImagePath;

    if (!string.IsNullOrWhiteSpace(imagePath) &&
        File.Exists(imagePath))
    {
        SetProfileImage(imagePath);
    }
}

private void ChooseProfileImageButton_Click(
    object sender,
    RoutedEventArgs e)
{
    var dialog = new OpenFileDialog
    {
        Title = "Seleccionar fotografía de perfil",
        Filter =
            "Imágenes|*.png;*.jpg;*.jpeg;*.webp;*.bmp",
        Multiselect = false
    };

    if (dialog.ShowDialog(this) != true)
        return;

    try
    {
        string profileDirectory = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData
            ),
            "LocalAIHub",
            "Profile"
        );

        Directory.CreateDirectory(profileDirectory);

        string extension = Path.GetExtension(dialog.FileName);

        string destinationPath = Path.Combine(
    profileDirectory,
    $"profile_{Guid.NewGuid():N}{extension}"
);

        File.Copy(
            dialog.FileName,
            destinationPath,
            true
        );

        _appSettings.ProfileImagePath = destinationPath;

        SetProfileImage(destinationPath);
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo cargar la fotografía:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}

private void SetProfileImage(string imagePath)
{
    var image = new BitmapImage();

    image.BeginInit();
    image.CacheOption = BitmapCacheOption.OnLoad;
    image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
    image.UriSource = new Uri(imagePath, UriKind.Absolute);
    image.EndInit();

    image.Freeze();

    ProfilePreviewImage.Source = image;
    SidebarProfileImage.Source = image;

    ProfilePreviewImage.Visibility = Visibility.Visible;
    SidebarProfileImage.Visibility = Visibility.Visible;

    ProfilePreviewPlaceholder.Visibility = Visibility.Collapsed;
    SidebarProfilePlaceholder.Visibility = Visibility.Collapsed;
}

private async void SaveProfileButton_Click(
    object sender,
    RoutedEventArgs e)
{
    try
    {
        string developerName = DeveloperNameInput.Text.Trim();

        if (string.IsNullOrWhiteSpace(developerName))
        {
            developerName = "Programador";
        }

        _appSettings.DeveloperName = developerName;

        await _settingsService.SaveAsync(_appSettings);

        SidebarDeveloperNameText.Text = developerName;

        MessageBox.Show(
            "Tu perfil se guardó correctamente.",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo guardar el perfil:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}


private async void SaveThemeButton_Click(
    object sender,
    RoutedEventArgs e)
{
    try
    {
        _appSettings.Theme =
            LightThemeRadio.IsChecked == true
                ? "Light"
                : "Dark";

        _themeService.Apply(this, _appSettings.Theme);

        await _settingsService.SaveAsync(_appSettings);

        MessageBox.Show(
            "La apariencia se guardó correctamente.",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo guardar la apariencia:\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}


private async void SaveTavilyKeyButton_Click(
    object sender,
    RoutedEventArgs e)
{
    try
    {
        string selectedProvider =
            (SearchProviderComboBox.SelectedItem as ComboBoxItem)
            ?.Content?.ToString() ?? "SearXNG";

        string instanceUrl = SearXNGInstanceUrlInput.Text.Trim();
        string apiKey = TavilyApiKeyInput.Password.Trim();

        if (selectedProvider == "SearXNG")
        {
            if (string.IsNullOrWhiteSpace(instanceUrl))
            {
                MessageBox.Show(
                    "Ingresá la dirección de tu instancia SearXNG.",
                    "Configuración",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            if (!Uri.TryCreate(instanceUrl, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttps &&
                 !(uri.Scheme == Uri.UriSchemeHttp &&
                   uri.IsLoopback)))
            {
                MessageBox.Show(
                    "La dirección debe ser una URL HTTPS válida. " +
                    "HTTP solo está permitido para direcciones locales.",
                    "Configuración",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }
        }
        else if (selectedProvider == "Tavily" &&
                 string.IsNullOrWhiteSpace(apiKey))
        {
            MessageBox.Show(
                "Ingresá una API Key de Tavily.",
                "Configuración",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );

            return;
        }

        _appSettings.SearchProvider = selectedProvider;
        _appSettings.SearXNGInstanceUrl = instanceUrl;

        if (!string.IsNullOrWhiteSpace(apiKey))
            _appSettings.TavilyApiKey = apiKey;

        await _settingsService.SaveAsync(_appSettings);

        MessageBox.Show(
            "La configuración de búsqueda se guardó correctamente.",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo guardar la configuración:\n\n{ex.Message}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
}



private async void TestTavilyConnectionButton_Click(
    object sender,
    RoutedEventArgs e)
{
    string selectedProvider =
        (SearchProviderComboBox.SelectedItem as ComboBoxItem)
        ?.Content?.ToString() ?? "SearXNG";

    TestTavilyConnectionButton.IsEnabled = false;
    TestTavilyConnectionButton.Content = "Conectando...";

    try
    {
        List<WebSearchResult> results;

        if (selectedProvider == "Tavily")
        {
            string apiKey = TavilyApiKeyInput.Password.Trim();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                MessageBox.Show(
                    "Ingresá una API Key de Tavily antes de probar la conexión.",
                    "Tavily",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            var webSearchService = new WebSearchService(apiKey);

            results = await webSearchService.SearchAsync(
    new SearchRequest
    {
        Query = "Prueba de conexión a Internet",
        OriginalQuery = "Prueba de conexión a Internet",
        Intent = SearchIntent.General,
        MaxResults = 1
    }
);
        }
        else
        {
            string instanceUrl = SearXNGInstanceUrlInput.Text.Trim();

            if (string.IsNullOrWhiteSpace(instanceUrl))
            {
                MessageBox.Show(
                    "Ingresá la dirección de tu instancia SearXNG.",
                    "SearXNG",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );

                return;
            }

            var provider = new SearXNGSearchProvider(instanceUrl);

            var searchRequest = new SearchRequest
{
    Query = "Prueba de conexión a Internet",
    OriginalQuery = "Prueba de conexión a Internet",
    Intent = SearchIntent.General,
    MaxResults = 1
};

results = (await provider.SearchAsync(searchRequest))
    .Select(result => new WebSearchResult
    {
        Title = result.Title,
        Url = result.Url,
        Content = result.Content
    })
    .ToList();
        }

        MessageBox.Show(
            $"¡Conexión exitosa con {selectedProvider}!\n\n" +
            $"Resultados recibidos: {results.Count}",
            "LOCAL AI HUB",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
    catch (Exception ex)
    {
        MessageBox.Show(
            $"No se pudo conectar con {selectedProvider}.\n\n" +
            $"Detalle: {ex.Message}",
            "Error de conexión",
            MessageBoxButton.OK,
            MessageBoxImage.Error
        );
    }
    finally
    {
        TestTavilyConnectionButton.IsEnabled = true;
        TestTavilyConnectionButton.Content = "Probar conexión";
    }
}

private void SearchProviderComboBox_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
{
    UpdateSearchProviderPanels();
}

private void UpdateSearchProviderPanels()
{
    string selectedProvider =
        (SearchProviderComboBox.SelectedItem as ComboBoxItem)
        ?.Content?.ToString() ?? "SearXNG";

    SearXNGSettingsPanel.Visibility =
        selectedProvider == "SearXNG"
            ? Visibility.Visible
            : Visibility.Collapsed;

    TavilySettingsPanel.Visibility =
        selectedProvider == "Tavily"
            ? Visibility.Visible
            : Visibility.Collapsed;
}


}
