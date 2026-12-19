using System.Management;

namespace ColonyDriverHub;

public static class DeviceScanner
{
    public static ScanReport Scan()
    {
        var report = new ScanReport { ScannedAt = DateTimeOffset.Now };
        report.Computer = ReadComputerInfo();

        var drivers = ReadSignedDrivers();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, PNPClass, PNPDeviceID, Status, ConfigManagerErrorCode, HardwareID FROM Win32_PnPEntity");

        foreach (ManagementObject item in searcher.Get())
        {
            using (item)
            {
                var id = ReadString(item, "PNPDeviceID");
                if (string.IsNullOrWhiteSpace(id)) continue;

                int? code = ReadInt(item, "ConfigManagerErrorCode");
                var status = ReadString(item, "Status");
                var category = code == 28 ? "missing"
                    : code.HasValue && code.Value != 0 ? "problem"
                    : code == 0 && string.Equals(status, "OK", StringComparison.OrdinalIgnoreCase) ? "working"
                    : "unknown";

                drivers.TryGetValue(id, out var driver);
                report.Devices.Add(new DeviceInfo
                {
                    Name = ReadString(item, "Name") is { Length: > 0 } name ? name : "Unknown device",
                    Class = ReadString(item, "PNPClass"),
                    InstanceId = id,
                    Status = status,
                    ProblemCode = code,
                    Category = category,
                    HardwareIds = ReadStringArray(item, "HardwareID"),
                    DriverProvider = driver?.Provider,
                    DriverVersion = driver?.Version,
                    DriverDate = driver?.Date,
                    InfName = driver?.Inf
                });
            }
        }

        report.Devices = report.Devices.OrderBy(d => d.Category == "missing" ? 0 : d.Category == "problem" ? 1 : d.Category == "unknown" ? 2 : 3)
            .ThenBy(d => d.Name, StringComparer.OrdinalIgnoreCase).ToList();
        return report;
    }

    private static ComputerInfo ReadComputerInfo()
    {
        var info = new ComputerInfo { Name = Environment.MachineName, Architecture = Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit" };
        try
        {
            using var csSearch = new ManagementObjectSearcher("SELECT Manufacturer, Model FROM Win32_ComputerSystem");
            foreach (ManagementObject x in csSearch.Get())
            {
                using (x) { info.Manufacturer = ReadString(x, "Manufacturer"); info.Model = ReadString(x, "Model"); }
                break;
            }
            using var osSearch = new ManagementObjectSearcher("SELECT Caption, Version, BuildNumber, OSArchitecture FROM Win32_OperatingSystem");
            foreach (ManagementObject x in osSearch.Get())
            {
                using (x) { info.Windows = $"{ReadString(x, "Caption")} {ReadString(x, "Version")} (Build {ReadString(x, "BuildNumber")})"; info.Architecture = ReadString(x, "OSArchitecture"); }
                break;
            }
        }
        catch { /* Keep available information; scan details will report their own errors. */ }
        return info;
    }

    private static Dictionary<string, DriverInfo> ReadSignedDrivers()
    {
        var result = new Dictionary<string, DriverInfo>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, DriverProviderName, DriverVersion, DriverDate, InfName FROM Win32_PnPSignedDriver");
            foreach (ManagementObject x in searcher.Get())
            {
                using (x)
                {
                    var id = ReadString(x, "DeviceID");
                    if (id.Length == 0) continue;
                    result[id] = new DriverInfo(ReadString(x, "DriverProviderName"),
                        ReadString(x, "DriverVersion"), ReadString(x, "DriverDate"), ReadString(x, "InfName"));
                }
            }
        }
        catch { /* Driver metadata is optional; PnP status remains useful. */ }
        return result;
    }

    private static string ReadString(ManagementBaseObject item, string property)
    {
        try { return Convert.ToString(item[property])?.Trim() ?? ""; } catch { return ""; }
    }

    private static int? ReadInt(ManagementBaseObject item, string property)
    {
        try { var value = item[property]; return value is null ? null : Convert.ToInt32(value); } catch { return null; }
    }

    private static string[] ReadStringArray(ManagementBaseObject item, string property)
    {
        try
        {
            if (item[property] is Array values)
                return values.Cast<object>().Select(v => Convert.ToString(v) ?? "").Where(v => v.Length > 0).ToArray();
        }
        catch { }
        return [];
    }

    private sealed record DriverInfo(string Provider, string Version, string Date, string Inf);
}
