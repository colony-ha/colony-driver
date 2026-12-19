[CmdletBinding()]
param([string]$OutputPath = (Join-Path (Get-Location) "colony-driver-report.json"))

$ErrorActionPreference = "Stop"

function Get-DevicePropertyValue {
    param([string]$InstanceId, [string]$KeyName)
    try {
        $item = Get-PnpDeviceProperty -InstanceId $InstanceId -KeyName $KeyName -ErrorAction Stop
        return $item.Data
    } catch { return $null }
}

Write-Host "COLONY DRIVER HUB - Windows scan" -ForegroundColor Yellow
Write-Host "Reading Plug and Play device information. Nothing will be installed or changed." -ForegroundColor Gray

$os = Get-CimInstance Win32_OperatingSystem
$cs = Get-CimInstance Win32_ComputerSystem
$signedDrivers = @{}
try {
    Get-CimInstance Win32_PnPSignedDriver | ForEach-Object {
        if ($_.DeviceID) { $signedDrivers[$_.DeviceID.ToUpperInvariant()] = $_ }
    }
} catch {
    Write-Warning "Could not read signed driver details: $($_.Exception.Message)"
}

$devices = @(Get-PnpDevice | ForEach-Object {
    $p = $_
    $id = [string]$p.InstanceId
    $driver = $signedDrivers[$id.ToUpperInvariant()]
    $hardwareIds = @(Get-DevicePropertyValue -InstanceId $id -KeyName 'DEVPKEY_Device_HardwareIds')
    $problemCode = Get-DevicePropertyValue -InstanceId $id -KeyName 'DEVPKEY_Device_ProblemCode'
    if ($null -eq $problemCode) { $problemCode = 0 }
    $problemCode = [int]$problemCode

    # Code 28 is Windows' explicit "drivers not installed" condition.
    # Other non-zero problem codes are device/configuration issues, not proof of a missing driver.
    if ($problemCode -eq 28) {
        $category = 'missing'
    } elseif ($problemCode -ne 0 -or $p.Status -ne 'OK') {
        $category = 'problem'
    } else {
        $category = 'working'
    }

    [pscustomobject]@{
        name = [string]$p.FriendlyName
        class = [string]$p.Class
        instanceId = $id
        status = [string]$p.Status
        problemCode = $problemCode
        category = $category
        hardwareIds = @($hardwareIds | ForEach-Object { [string]$_ })
        driverProvider = if ($driver) { [string]$driver.DriverProviderName } else { $null }
        driverVersion = if ($driver) { [string]$driver.DriverVersion } else { $null }
        driverDate = if ($driver -and $driver.DriverDate) { ([datetime]$driver.DriverDate).ToString('yyyy-MM-dd') } else { $null }
        infName = if ($driver) { [string]$driver.InfName } else { $null }
    }
})

$report = [ordered]@{
    schemaVersion = 1
    scannedAt = (Get-Date).ToString('o')
    computer = [ordered]@{
        name = $env:COMPUTERNAME
        manufacturer = [string]$cs.Manufacturer
        model = [string]$cs.Model
        windows = [string]$os.Caption + ' ' + [string]$os.Version + ' (Build ' + [string]$os.BuildNumber + ')'
        architecture = [string]$os.OSArchitecture
    }
    devices = $devices
}

$json = $report | ConvertTo-Json -Depth 8
$fullPath = [System.IO.Path]::GetFullPath($OutputPath)
[System.IO.File]::WriteAllText($fullPath, $json, [System.Text.UTF8Encoding]::new($false))
Write-Host ""
Write-Host "Scan complete: $($devices.Count) devices" -ForegroundColor Green
Write-Host "Report saved to: $fullPath" -ForegroundColor Cyan
Write-Host "Import this JSON report into the COLONY DRIVER HUB website."
