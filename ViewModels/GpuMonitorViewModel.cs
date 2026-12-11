
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LocalAIHub.ViewModels;

public class GpuMonitorViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private string _gpuName = "";
    private string _gpuLoadText = "--";
    private double _gpuLoadPercent;
    private string _temperaturesText = "No disponibles";
    private string _memoryUsedText = "--";
    private string _memoryFreeText = "--";
    private string _memoryUsageText = "No disponible";
    private double _memoryUsagePercent;

    public string GpuName
    {
        get => _gpuName;
        set => SetField(ref _gpuName, value);
    }

    public string GpuLoadText
    {
        get => _gpuLoadText;
        set => SetField(ref _gpuLoadText, value);
    }

    public double GpuLoadPercent
    {
        get => _gpuLoadPercent;
        set => SetField(ref _gpuLoadPercent, Math.Clamp(value, 0, 100));
    }

    public string TemperaturesText
    {
        get => _temperaturesText;
        set => SetField(ref _temperaturesText, value);
    }

    public string MemoryUsedText
    {
        get => _memoryUsedText;
        set => SetField(ref _memoryUsedText, value);
    }

    public string MemoryFreeText
    {
        get => _memoryFreeText;
        set => SetField(ref _memoryFreeText, value);
    }

    public string MemoryUsageText
    {
        get => _memoryUsageText;
        set => SetField(ref _memoryUsageText, value);
    }

    public double MemoryUsagePercent
    {
        get => _memoryUsagePercent;
        set => SetField(ref _memoryUsagePercent, Math.Clamp(value, 0, 100));
    }

    private void SetField<T>(
        ref T field,
        T value,
        [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName)
        );
    }
}
