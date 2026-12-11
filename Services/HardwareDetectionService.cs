
using System.Management;
using System.Runtime.InteropServices;
using LocalAIHub.Models;

namespace LocalAIHub.Services;

public class HardwareDetectionService
{
    public HardwareInfo DetectHardware()
    {
        var hardware = new HardwareInfo();

        DetectCpu(hardware);
        DetectMemory(hardware);
        DetectGpus(hardware);

        return hardware;
    }

    private static void DetectCpu(HardwareInfo hardware)
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"
        );

        using var results = searcher.Get();

        foreach (ManagementObject processor in results)
        {
            using (processor)
            {
                if (hardware.CpuName == "Desconocido")
                {
                    hardware.CpuName =
                        processor["Name"]?.ToString()?.Trim() ?? "Desconocido";
                }

                hardware.CpuCores += Convert.ToInt32(
                    processor["NumberOfCores"] ?? 0
                );

                hardware.CpuThreads += Convert.ToInt32(
                    processor["NumberOfLogicalProcessors"] ?? 0
                );
            }
        }
    }

    private static void DetectMemory(HardwareInfo hardware)
    {
        var memory = new MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };

        if (!GlobalMemoryStatusEx(ref memory))
            return;

        hardware.TotalRamBytes = (long)memory.TotalPhysical;
        hardware.AvailableRamBytes = (long)memory.AvailablePhysical;
    }

    private static void DetectGpus(HardwareInfo hardware)
    {
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, AdapterCompatibility, DriverVersion FROM Win32_VideoController"
        );

        using var results = searcher.Get();

        foreach (ManagementObject gpu in results)
        {
            using (gpu)
            {
                string name =
                    gpu["Name"]?.ToString()?.Trim() ?? "Desconocida";

                string manufacturer =
                    gpu["AdapterCompatibility"]?.ToString()?.Trim()
                    ?? "Desconocido";

                string driver =
                    gpu["DriverVersion"]?.ToString()?.Trim()
                    ?? "Desconocida";

                hardware.GPUs.Add(new GPUInfo
                {
                    Name = name,
                    Manufacturer = manufacturer,
                    DriverVersion = driver,
                    DedicatedMemoryBytes = null
                });
            }
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(
        ref MemoryStatusEx buffer
    );

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

public (long TotalBytes, long AvailableBytes) GetMemoryInfo()
{
    var memory = new MemoryStatusEx
    {
        Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
    };

    if (!GlobalMemoryStatusEx(ref memory))
        throw new InvalidOperationException(
            "No se pudo consultar la memoria del sistema."
        );

    return (
        (long)memory.TotalPhysical,
        (long)memory.AvailablePhysical
    );
}


}
