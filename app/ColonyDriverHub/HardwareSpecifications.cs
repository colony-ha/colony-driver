using System.Management;

namespace ColonyDriverHub;

public static class HardwareSpecifications
{
    public static object Read()
    {
        var system = First("SELECT Manufacturer, Model, SystemType, TotalPhysicalMemory, NumberOfProcessors, Domain, UserName FROM Win32_ComputerSystem");
        var os = First("SELECT Caption, Version, BuildNumber, OSArchitecture, InstallDate, LastBootUpTime, SystemDrive, WindowsDirectory FROM Win32_OperatingSystem");
        var board = First("SELECT Manufacturer, Product, Version, SerialNumber FROM Win32_BaseBoard");
        var bios = First("SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate, Version FROM Win32_BIOS");

        var processors = Query("SELECT Name, Manufacturer, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, CurrentClockSpeed, ProcessorId, SocketDesignation, L2CacheSize, L3CacheSize, VirtualizationFirmwareEnabled, AddressWidth FROM Win32_Processor")
            .Select(x => new {
                name = S(x, "Name"), manufacturer = S(x, "Manufacturer"),
                cores = N(x, "NumberOfCores"), logicalProcessors = N(x, "NumberOfLogicalProcessors"),
                maxClockMHz = N(x, "MaxClockSpeed"), currentClockMHz = N(x, "CurrentClockSpeed"),
                processorId = S(x, "ProcessorId"), socket = S(x, "SocketDesignation"),
                l2CacheKB = N(x, "L2CacheSize"), l3CacheKB = N(x, "L3CacheSize"),
                virtualizationFirmwareEnabled = B(x, "VirtualizationFirmwareEnabled"),
                addressWidth = N(x, "AddressWidth")
            }).ToArray();

        var memoryModules = Query("SELECT BankLabel, DeviceLocator, Manufacturer, PartNumber, SerialNumber, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, MemoryType, FormFactor, DataWidth, TotalWidth FROM Win32_PhysicalMemory")
            .Select(x => new {
                bank = S(x, "BankLabel"), slot = S(x, "DeviceLocator"),
                manufacturer = S(x, "Manufacturer"), partNumber = S(x, "PartNumber").Trim(),
                serialNumber = S(x, "SerialNumber").Trim(), capacityBytes = U(x, "Capacity"),
                capacity = Bytes(U(x, "Capacity")), speedMHz = N(x, "Speed"),
                configuredSpeedMHz = N(x, "ConfiguredClockSpeed"),
                memoryType = MemoryType(N(x, "SMBIOSMemoryType") is var sm && sm != 0 ? sm : N(x, "MemoryType")),
                formFactor = FormFactor(N(x, "FormFactor")),
                dataWidth = N(x, "DataWidth"), totalWidth = N(x, "TotalWidth")
            }).ToArray();

        var video = Query("SELECT Name, AdapterCompatibility, VideoProcessor, DriverVersion, DriverDate, AdapterRAM, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate, VideoModeDescription, PNPDeviceID FROM Win32_VideoController")
            .Select(x => new {
                name = S(x, "Name"), manufacturer = S(x, "AdapterCompatibility"),
                videoProcessor = S(x, "VideoProcessor"), driverVersion = S(x, "DriverVersion"),
                driverDate = S(x, "DriverDate"), adapterMemoryBytes = U(x, "AdapterRAM"),
                adapterMemory = Bytes(U(x, "AdapterRAM")),
                resolution = Resolution(N(x, "CurrentHorizontalResolution"), N(x, "CurrentVerticalResolution")),
                refreshRateHz = N(x, "CurrentRefreshRate"),
                videoMode = S(x, "VideoModeDescription"), deviceId = S(x, "PNPDeviceID")
            }).ToArray();

        var physicalDisks = Query("SELECT Model, Manufacturer, InterfaceType, MediaType, Size, FirmwareRevision, SerialNumber, PNPDeviceID, Status FROM Win32_DiskDrive")
            .Select(x => new {
                model = S(x, "Model"), manufacturer = S(x, "Manufacturer"),
                interfaceType = S(x, "InterfaceType"), mediaType = S(x, "MediaType"),
                sizeBytes = U(x, "Size"), capacity = Bytes(U(x, "Size")),
                firmware = S(x, "FirmwareRevision"), serialNumber = S(x, "SerialNumber").Trim(),
                deviceId = S(x, "PNPDeviceID"), status = S(x, "Status")
            }).ToArray();

        var volumes = Query("SELECT DeviceID, VolumeName, FileSystem, DriveType, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType = 3")
            .Select(x => {
                var size = U(x, "Size"); var free = U(x, "FreeSpace");
                return new {
                    drive = S(x, "DeviceID"), label = S(x, "VolumeName"),
                    fileSystem = S(x, "FileSystem"), sizeBytes = size,
                    total = Bytes(size), freeBytes = free, freeSpace = Bytes(free),
                    usedBytes = size >= free ? size - free : 0,
                    used = Bytes(size >= free ? size - free : 0),
                    usedPercent = size > 0 ? Math.Round((double)(size - free) / size * 100, 1) : 0
                };
            }).ToArray();

        var network = Query("SELECT Name, Manufacturer, NetConnectionID, MACAddress, Speed, AdapterType, NetEnabled, PhysicalAdapter, PNPDeviceID FROM Win32_NetworkAdapter")
            .Where(x => B(x, "PhysicalAdapter") || !string.IsNullOrWhiteSpace(S(x, "NetConnectionID")))
            .Select(x => new {
                name = S(x, "Name"), manufacturer = S(x, "Manufacturer"),
                connection = S(x, "NetConnectionID"), macAddress = S(x, "MACAddress"),
                speedBitsPerSecond = U(x, "Speed"), speed = NetworkSpeed(U(x, "Speed")),
                adapterType = S(x, "AdapterType"), enabled = B(x, "NetEnabled"),
                physical = B(x, "PhysicalAdapter"), deviceId = S(x, "PNPDeviceID")
            }).ToArray();

        var audio = Query("SELECT Name, Manufacturer, ProductName, Status, PNPDeviceID FROM Win32_SoundDevice")
            .Select(x => new { name = S(x, "Name"), manufacturer = S(x, "Manufacturer"), product = S(x, "ProductName"), status = S(x, "Status"), deviceId = S(x, "PNPDeviceID") }).ToArray();

        var batteries = Query("SELECT Name, Manufacturer, BatteryStatus, EstimatedChargeRemaining, DesignCapacity, FullChargeCapacity, Chemistry FROM Win32_Battery")
            .Select(x => new {
                name = S(x, "Name"), manufacturer = S(x, "Manufacturer"),
                status = N(x, "BatteryStatus"), chargePercent = N(x, "EstimatedChargeRemaining"),
                designCapacity = N(x, "DesignCapacity"), fullChargeCapacity = N(x, "FullChargeCapacity"),
                chemistry = S(x, "Chemistry")
            }).ToArray();

        var totalRam = memoryModules.Aggregate(0UL, (sum, item) => sum + item.capacityBytes);
        var boot = ParseWmiDate(S(os, "LastBootUpTime"));
        var elapsed = boot.HasValue ? DateTime.Now - boot.Value : TimeSpan.Zero;
        var uptime = boot.HasValue ? $"{(int)elapsed.TotalDays} days {elapsed.Hours} hours {elapsed.Minutes} minutes" : "";

        return new {
            generatedAt = DateTimeOffset.Now,
            computer = new {
                name = Environment.MachineName, manufacturer = S(system, "Manufacturer"),
                model = S(system, "Model"), systemType = S(system, "SystemType"),
                domain = S(system, "Domain"), physicalProcessors = N(system, "NumberOfProcessors"),
                installedMemoryBytes = totalRam > 0 ? totalRam : U(system, "TotalPhysicalMemory"),
                installedMemory = Bytes(totalRam > 0 ? totalRam : U(system, "TotalPhysicalMemory"))
            },
            operatingSystem = new {
                name = S(os, "Caption"), version = S(os, "Version"), build = S(os, "BuildNumber"),
                architecture = S(os, "OSArchitecture"), installDate = ParseWmiDate(S(os, "InstallDate"))?.ToString("yyyy-MM-dd") ?? "",
                lastBoot = boot?.ToString("yyyy-MM-dd HH:mm:ss") ?? "", uptime,
                systemDrive = S(os, "SystemDrive"), windowsDirectory = S(os, "WindowsDirectory")
            },
            processor = processors,
            memory = new {
                totalBytes = totalRam, total = Bytes(totalRam), moduleCount = memoryModules.Length,
                memoryType = memoryModules.Select(m => m.memoryType).Where(v => v != "Unknown").Distinct().ToArray(),
                modules = memoryModules
            },
            motherboard = new {
                manufacturer = S(board, "Manufacturer"), model = S(board, "Product"),
                version = S(board, "Version"), serialNumber = S(board, "SerialNumber").Trim()
            },
            bios = new {
                manufacturer = S(bios, "Manufacturer"), version = S(bios, "SMBIOSBIOSVersion"),
                releaseDate = ParseWmiDate(S(bios, "ReleaseDate"))?.ToString("yyyy-MM-dd") ?? "",
                firmware = S(bios, "Version")
            },
            graphics = video,
            storage = new { physicalDisks, volumes },
            network,
            audio,
            battery = batteries,
            availability = new {
                temperatureSensors = "Not exposed by standard Windows WMI on many PCs; omitted rather than guessed.",
                memoryTimings = "Module speed is reported when Windows firmware exposes it.",
                gpuMemory = "Windows may report a capped AdapterRAM value for graphics devices with more than 4 GB."
            }
        };
    }

    private static ManagementBaseObject? First(string query)
    {
        try { using var s = new ManagementObjectSearcher(query); foreach (ManagementBaseObject x in s.Get()) return x; } catch { }
        return null;
    }

    private static List<ManagementBaseObject> Query(string query)
    {
        var result = new List<ManagementBaseObject>();
        try { using var s = new ManagementObjectSearcher(query); foreach (ManagementBaseObject x in s.Get()) result.Add(x); } catch { }
        return result;
    }

    private static string S(ManagementBaseObject? x, string key) { try { return Convert.ToString(x?[key])?.Trim() ?? ""; } catch { return ""; } }
    private static int N(ManagementBaseObject? x, string key) { try { return Convert.ToInt32(x?[key] ?? 0); } catch { return 0; } }
    private static ulong U(ManagementBaseObject? x, string key) { try { return Convert.ToUInt64(x?[key] ?? 0); } catch { return 0; } }
    private static bool B(ManagementBaseObject? x, string key) { try { return Convert.ToBoolean(x?[key] ?? false); } catch { return false; } }

    private static string Bytes(ulong bytes) => bytes == 0 ? "" : bytes >= 1024UL * 1024 * 1024
        ? $"{bytes / (1024d * 1024 * 1024):0.##} GB"
        : bytes >= 1024UL * 1024 ? $"{bytes / (1024d * 1024):0.##} MB" : $"{bytes:N0} bytes";

    private static string NetworkSpeed(ulong bits)
    {
        // WMI can expose ulong.MaxValue as an uninitialized/sentinel speed.
        // Ignore impossible values instead of presenting a fabricated network rate.
        if (bits == 0 || bits > 1_000_000_000_000UL) return "";
        return bits >= 1_000_000_000
            ? $"{bits / 1_000_000_000d:0.##} Gbps"
            : $"{bits / 1_000_000d:0.##} Mbps";
    }

    private static string Resolution(int width, int height) => width > 0 && height > 0 ? $"{width} × {height}" : "";

    private static string MemoryType(int value) => value switch {
        20 => "DDR", 21 => "DDR2", 24 => "DDR3", 26 => "DDR4", 34 => "DDR5",
        30 => "LPDDR4", 35 => "LPDDR5", _ => "Unknown"
    };

    private static string FormFactor(int value) => value switch {
        8 => "DIMM", 12 => "SO-DIMM", 13 => "Micro-DIMM", 14 => "Mini-DIMM", _ => value == 0 ? "" : $"Other ({value})"
    };

    private static DateTime? ParseWmiDate(string value)
    {
        try { return string.IsNullOrWhiteSpace(value) ? null : ManagementDateTimeConverter.ToDateTime(value); }
        catch { return null; }
    }
}
