
using LibreHardwareMonitor.Hardware;
using LocalAIHub.Models;

namespace LocalAIHub.Services;

public class GpuMonitoringService : IDisposable
{
    private readonly Computer _computer;
    private bool _disposed;

    public GpuMonitoringService()
    {
        _computer = new Computer
        {
            IsGpuEnabled = true
        };

        _computer.Open();
    }

    public IReadOnlyList<GpuSensorReading> GetGpuSensors()
    {
        if (_disposed)
            return [];

        var readings = new List<GpuSensorReading>();

        foreach (var hardware in _computer.Hardware)
        {
            if (!IsGpu(hardware.HardwareType))
                continue;

            UpdateHardwareSensors(hardware, readings);
        }

        return readings;
    }

    private static bool IsGpu(HardwareType type)
    {
        return type == HardwareType.GpuAmd
            || type == HardwareType.GpuNvidia
            || type == HardwareType.GpuIntel;
    }

    private static void UpdateHardwareSensors(
        IHardware hardware,
        List<GpuSensorReading> readings)
    {
        hardware.Update();

        foreach (var sensor in hardware.Sensors)
        {
            readings.Add(new GpuSensorReading
            {
                GpuName = hardware.Name,
                SensorName = sensor.Name,
                SensorType = sensor.SensorType.ToString(),
                Value = sensor.Value
            });
        }

        foreach (var subHardware in hardware.SubHardware)
        {
            UpdateHardwareSensors(subHardware, readings);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _computer.Close();
        _disposed = true;

        GC.SuppressFinalize(this);
    }
}
