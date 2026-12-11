
namespace LocalAIHub.Models;

public class HardwareInfo
{
    public string CpuName { get; set; } = "Desconocido";

    public int CpuCores { get; set; }

    public int CpuThreads { get; set; }

    public long TotalRamBytes { get; set; }

    public long AvailableRamBytes { get; set; }

    public List<GPUInfo> GPUs { get; set; } = [];

    public string TotalRamText =>
        $"{TotalRamBytes / 1024d / 1024d / 1024d:0.0} GB";

    public string AvailableRamText =>
        $"{AvailableRamBytes / 1024d / 1024d / 1024d:0.0} GB";
}

public class GPUInfo
{
    public string Name { get; set; } = "Desconocida";

    public string Manufacturer { get; set; } = "Desconocido";

    public string DriverVersion { get; set; } = "Desconocida";

    public long? DedicatedMemoryBytes { get; set; }
}
