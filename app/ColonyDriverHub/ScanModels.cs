namespace ColonyDriverHub;

public sealed class ScanReport
{
    public int SchemaVersion { get; set; } = 1;
    public DateTimeOffset ScannedAt { get; set; }
    public ComputerInfo Computer { get; set; } = new();
    public List<DeviceInfo> Devices { get; set; } = [];
}

public sealed class ComputerInfo
{
    public string Name { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Model { get; set; } = "";
    public string Windows { get; set; } = "";
    public string Architecture { get; set; } = "";
}

public sealed class DeviceInfo
{
    public string Name { get; set; } = "Unknown device";
    public string Class { get; set; } = "";
    public string InstanceId { get; set; } = "";
    public string Status { get; set; } = "";
    public int? ProblemCode { get; set; }
    public string Category { get; set; } = "unknown";
    public string[] HardwareIds { get; set; } = [];
    public string? DriverProvider { get; set; }
    public string? DriverVersion { get; set; }
    public string? DriverDate { get; set; }
    public string? InfName { get; set; }
}
