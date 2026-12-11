
namespace LocalAIHub.Models;

public class GpuSensorReading
{
    public string GpuName { get; set; } = "";
    public string SensorName { get; set; } = "";
    public string SensorType { get; set; } = "";
    public float? Value { get; set; }
}
