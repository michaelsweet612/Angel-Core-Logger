<#
.SYNOPSIS
    Angel Core Logger - PowerShell Deep Background & System Activity Engine
.DESCRIPTION
    Captures visible activity AND hidden Windows background activity in real time:
      1. Hidden Background Process Spawns (Parent chain, decoded CommandLine, Publisher Signature, Hosted Services)
      2. Hardware Privacy Access (Microphone, Webcam & Location via Windows ConsentStore)
      3. Outbound Network Connections & Newly Opened Listening Ports (fast netstat + DNS mapping)
      4. Background DNS Lookups & Telemetry Domains
      5. Silent Windows Scheduled Tasks & Windows Service State Transitions
      6. Persistence Watchers (HKCU/HKLM Run, Startup Folder) & Temp/Downloads Executable Drops
      7. Foreground Apps & Active Window / Browser Tab Switches
#>

param(
    [switch]$GuiStream,
    [switch]$NoFilterIP,
    [switch]$NoDeepBackground,
    [switch]$AdminMode,
    [switch]$NoFileLog,
    [int]$PollMs = 900
)

$ErrorActionPreference = "SilentlyContinue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# =========================================================================
# 1. CONFIGURATION, PATHS & LIVE SETTINGS SYNC
# =========================================================================
$AppDataDir      = Join-Path $env:LOCALAPPDATA "AngelSystemLoggerPro"
$SettingsPath    = Join-Path $AppDataDir "settings.json"
$ScanTriggerPath = Join-Path $AppDataDir "scan.trigger"
if (-not (Test-Path $AppDataDir)) {
    New-Item -ItemType Directory -Path $AppDataDir -Force | Out-Null
}

$Settings = [ordered]@{
    FilterIPAddresses      = (-not $NoFilterIP.IsPresent)
    DeepBackgroundMode     = (-not $NoDeepBackground.IsPresent)
    UseAdminFeatures       = $AdminMode.IsPresent
    EnableFileLogging      = $false
    PollIntervalMs         = $PollMs
    LogHiddenProcesses     = $true
    LogAppsAndWindows      = $true
    LogNetworkConnections  = $true
    LogListeningPorts      = $true
    LogDnsLookups          = $true
    LogHardwarePrivacy     = $true
    LogScheduledTasks      = $true
    LogWindowsServices     = $true
    LogFileDrops           = $true
    LogStartupChanges      = $true
    LogBatteryStatus       = $true
    BatteryIntervalMinutes = 5
    LogNotifications       = $true
    LogUsbDevices          = $true
    LogAudioBluetooth      = $true
    LogWifiNetwork         = $true
    LogClipboardActivity   = $true
    LogUserFileActivity    = $true
    LogInstalledApps       = $true
    LogWindowsUpdates      = $true
    LogDisplaySession      = $true
    LogFirewallChanges     = $true
    LogDefenderStatus      = $true
    LogPowerSleepWake      = $true
    LogDriveStorage        = $true
    LogPrinterActivity     = $true
    LogBrowserDownloads    = $true
    LogCpuSpikes           = $true
    LogMemorySpikes        = $true
    LogUdpSockets          = $true
    LogHostsFileChanges    = $true
    LogProxyVpnChanges     = $true
    LogEnvVarChanges       = $true
    LogLocalUsersGroups    = $true
    LogRemoteDesktopSessions = $true
    LogSharedFolders       = $true
    LogRecycleBinActivity  = $true
    LogRecentDocsActivity  = $true
    LogPowerPlanChanges    = $true
    LogSystemTimeChanges   = $true
    LogKernelDrivers       = $true
    LogCpuEveryPart        = $true
    LogGpuActivity         = $true
    LogDiskIoActivity      = $true
    LogNetBandwidth        = $true
    LogSystemToggles       = $true
    LogThermalSensors      = $true
    LogBrowserExtensions   = $true
    LogWindowsCertificates = $true
    LogDefenderExclusions  = $true
    LogUacElevationEvents  = $true
    LogMappedNetworkDrives = $true
    LogArpNeighborTable    = $true
    LogWindowsFeatures     = $true
    LogComPortSerial       = $true
    LogFontsInstalled      = $true
    LogAccessibilityTools  = $true
    LogVirtualMachines     = $true
    LogAppCrashDumps       = $true
    LogWindowsStoreApps    = $true
    LogActiveTcpStates     = $true
    ExcludedProcesses      = @("AngelSystemLoggerPro", "Start-LocalLogger")
}

$script:LastSettingsWriteUtc = [DateTime]::MinValue

function Sync-ExternalSettings {
    if (Test-Path $SettingsPath) {
        try {
            $fi = Get-Item $SettingsPath -ErrorAction Stop
            if ($fi.LastWriteTimeUtc -ne $script:LastSettingsWriteUtc) {
                $script:LastSettingsWriteUtc = $fi.LastWriteTimeUtc
                $raw = Get-Content $SettingsPath -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($null -ne $raw) {
                    if ($null -ne $raw.MaskIp)                 { $Settings.FilterIPAddresses     = [bool]$raw.MaskIp }
                    if ($null -ne $raw.DeepHiddenMode)         { $Settings.DeepBackgroundMode    = [bool]$raw.DeepHiddenMode }
                    if ($null -ne $raw.PollIntervalMs -and [int]$raw.PollIntervalMs -ge 250) {
                        $Settings.PollIntervalMs = [int]$raw.PollIntervalMs
                    }
                    if ($null -ne $raw.LogHiddenProcesses)     { $Settings.LogHiddenProcesses    = [bool]$raw.LogHiddenProcesses }
                    if ($null -ne $raw.LogAppsAndWindows)      { $Settings.LogAppsAndWindows     = [bool]$raw.LogAppsAndWindows }
                    if ($null -ne $raw.LogNetworkConnections)  { $Settings.LogNetworkConnections = [bool]$raw.LogNetworkConnections }
                    if ($null -ne $raw.LogListeningPorts)      { $Settings.LogListeningPorts     = [bool]$raw.LogListeningPorts }
                    if ($null -ne $raw.LogDnsLookups)          { $Settings.LogDnsLookups         = [bool]$raw.LogDnsLookups }
                    if ($null -ne $raw.LogHardwarePrivacy)     { $Settings.LogHardwarePrivacy    = [bool]$raw.LogHardwarePrivacy }
                    if ($null -ne $raw.LogScheduledTasks)      { $Settings.LogScheduledTasks     = [bool]$raw.LogScheduledTasks }
                    if ($null -ne $raw.LogWindowsServices)     { $Settings.LogWindowsServices    = [bool]$raw.LogWindowsServices }
                    if ($null -ne $raw.LogFileDrops)           { $Settings.LogFileDrops          = [bool]$raw.LogFileDrops }
                    if ($null -ne $raw.LogStartupChanges)      { $Settings.LogStartupChanges     = [bool]$raw.LogStartupChanges }
                    if ($null -ne $raw.LogBatteryStatus)       { $Settings.LogBatteryStatus      = [bool]$raw.LogBatteryStatus }
                    if ($null -ne $raw.BatteryIntervalMinutes -and [int]$raw.BatteryIntervalMinutes -ge 1) {
                        $Settings.BatteryIntervalMinutes = [int]$raw.BatteryIntervalMinutes
                    }
                    if ($null -ne $raw.LogNotifications)       { $Settings.LogNotifications      = [bool]$raw.LogNotifications }
                    if ($null -ne $raw.LogUsbDevices)          { $Settings.LogUsbDevices         = [bool]$raw.LogUsbDevices }
                    if ($null -ne $raw.LogAudioBluetooth)      { $Settings.LogAudioBluetooth     = [bool]$raw.LogAudioBluetooth }
                    if ($null -ne $raw.LogWifiNetwork)         { $Settings.LogWifiNetwork        = [bool]$raw.LogWifiNetwork }
                    if ($null -ne $raw.LogClipboardActivity)   { $Settings.LogClipboardActivity  = [bool]$raw.LogClipboardActivity }
                    if ($null -ne $raw.LogUserFileActivity)    { $Settings.LogUserFileActivity   = [bool]$raw.LogUserFileActivity }
                    if ($null -ne $raw.LogInstalledApps)       { $Settings.LogInstalledApps      = [bool]$raw.LogInstalledApps }
                    if ($null -ne $raw.LogWindowsUpdates)      { $Settings.LogWindowsUpdates     = [bool]$raw.LogWindowsUpdates }
                    if ($null -ne $raw.LogDisplaySession)      { $Settings.LogDisplaySession     = [bool]$raw.LogDisplaySession }
                    if ($null -ne $raw.LogFirewallChanges)     { $Settings.LogFirewallChanges    = [bool]$raw.LogFirewallChanges }
                    if ($null -ne $raw.LogDefenderStatus)      { $Settings.LogDefenderStatus     = [bool]$raw.LogDefenderStatus }
                    if ($null -ne $raw.LogPowerSleepWake)      { $Settings.LogPowerSleepWake     = [bool]$raw.LogPowerSleepWake }
                    if ($null -ne $raw.LogDriveStorage)        { $Settings.LogDriveStorage       = [bool]$raw.LogDriveStorage }
                    if ($null -ne $raw.LogPrinterActivity)     { $Settings.LogPrinterActivity    = [bool]$raw.LogPrinterActivity }
                    if ($null -ne $raw.LogBrowserDownloads)    { $Settings.LogBrowserDownloads   = [bool]$raw.LogBrowserDownloads }
                    if ($null -ne $raw.LogCpuSpikes)           { $Settings.LogCpuSpikes          = [bool]$raw.LogCpuSpikes }
                    if ($null -ne $raw.LogMemorySpikes)        { $Settings.LogMemorySpikes       = [bool]$raw.LogMemorySpikes }
                    if ($null -ne $raw.LogUdpSockets)          { $Settings.LogUdpSockets         = [bool]$raw.LogUdpSockets }
                    if ($null -ne $raw.LogHostsFileChanges)    { $Settings.LogHostsFileChanges   = [bool]$raw.LogHostsFileChanges }
                    if ($null -ne $raw.LogProxyVpnChanges)     { $Settings.LogProxyVpnChanges    = [bool]$raw.LogProxyVpnChanges }
                    if ($null -ne $raw.LogEnvVarChanges)       { $Settings.LogEnvVarChanges      = [bool]$raw.LogEnvVarChanges }
                    if ($null -ne $raw.LogLocalUsersGroups)    { $Settings.LogLocalUsersGroups   = [bool]$raw.LogLocalUsersGroups }
                    if ($null -ne $raw.LogRemoteDesktopSessions){ $Settings.LogRemoteDesktopSessions = [bool]$raw.LogRemoteDesktopSessions }
                    if ($null -ne $raw.LogSharedFolders)       { $Settings.LogSharedFolders      = [bool]$raw.LogSharedFolders }
                    if ($null -ne $raw.LogRecycleBinActivity)  { $Settings.LogRecycleBinActivity = [bool]$raw.LogRecycleBinActivity }
                    if ($null -ne $raw.LogRecentDocsActivity)  { $Settings.LogRecentDocsActivity = [bool]$raw.LogRecentDocsActivity }
                    if ($null -ne $raw.LogPowerPlanChanges)    { $Settings.LogPowerPlanChanges   = [bool]$raw.LogPowerPlanChanges }
                    if ($null -ne $raw.LogSystemTimeChanges)   { $Settings.LogSystemTimeChanges  = [bool]$raw.LogSystemTimeChanges }
                    if ($null -ne $raw.LogKernelDrivers)       { $Settings.LogKernelDrivers      = [bool]$raw.LogKernelDrivers }
                    if ($null -ne $raw.LogCpuEveryPart)        { $Settings.LogCpuEveryPart       = [bool]$raw.LogCpuEveryPart }
                    if ($null -ne $raw.LogGpuActivity)         { $Settings.LogGpuActivity        = [bool]$raw.LogGpuActivity }
                    if ($null -ne $raw.LogDiskIoActivity)      { $Settings.LogDiskIoActivity     = [bool]$raw.LogDiskIoActivity }
                    if ($null -ne $raw.LogNetBandwidth)        { $Settings.LogNetBandwidth       = [bool]$raw.LogNetBandwidth }
                    if ($null -ne $raw.LogSystemToggles)       { $Settings.LogSystemToggles      = [bool]$raw.LogSystemToggles }
                    if ($null -ne $raw.LogThermalSensors)      { $Settings.LogThermalSensors     = [bool]$raw.LogThermalSensors }
                    if ($null -ne $raw.LogBrowserExtensions)   { $Settings.LogBrowserExtensions  = [bool]$raw.LogBrowserExtensions }
                    if ($null -ne $raw.LogWindowsCertificates) { $Settings.LogWindowsCertificates = [bool]$raw.LogWindowsCertificates }
                    if ($null -ne $raw.LogDefenderExclusions)  { $Settings.LogDefenderExclusions = [bool]$raw.LogDefenderExclusions }
                    if ($null -ne $raw.LogUacElevationEvents)  { $Settings.LogUacElevationEvents = [bool]$raw.LogUacElevationEvents }
                    if ($null -ne $raw.LogMappedNetworkDrives) { $Settings.LogMappedNetworkDrives = [bool]$raw.LogMappedNetworkDrives }
                    if ($null -ne $raw.LogArpNeighborTable)    { $Settings.LogArpNeighborTable   = [bool]$raw.LogArpNeighborTable }
                    if ($null -ne $raw.LogWindowsFeatures)     { $Settings.LogWindowsFeatures    = [bool]$raw.LogWindowsFeatures }
                    if ($null -ne $raw.LogComPortSerial)       { $Settings.LogComPortSerial      = [bool]$raw.LogComPortSerial }
                    if ($null -ne $raw.LogFontsInstalled)      { $Settings.LogFontsInstalled     = [bool]$raw.LogFontsInstalled }
                    if ($null -ne $raw.LogAccessibilityTools)  { $Settings.LogAccessibilityTools = [bool]$raw.LogAccessibilityTools }
                    if ($null -ne $raw.LogVirtualMachines)     { $Settings.LogVirtualMachines    = [bool]$raw.LogVirtualMachines }
                    if ($null -ne $raw.LogAppCrashDumps)       { $Settings.LogAppCrashDumps      = [bool]$raw.LogAppCrashDumps }
                    if ($null -ne $raw.LogWindowsStoreApps)    { $Settings.LogWindowsStoreApps   = [bool]$raw.LogWindowsStoreApps }
                    if ($null -ne $raw.LogActiveTcpStates)     { $Settings.LogActiveTcpStates    = [bool]$raw.LogActiveTcpStates }
                    if ($null -ne $raw.ExcludedProcesses) {
                        $merged = New-Object System.Collections.Generic.HashSet[string]([System.StringComparer]::OrdinalIgnoreCase)
                        $merged.Add("AngelSystemLoggerPro") | Out-Null
                        $merged.Add("Start-LocalLogger") | Out-Null
                        foreach ($item in $raw.ExcludedProcesses) {
                            if (-not [string]::IsNullOrWhiteSpace([string]$item)) {
                                $merged.Add(([string]$item).Trim() -replace '\.exe$','') | Out-Null
                            }
                        }
                        $Settings.ExcludedProcesses = @($merged)
                    }
                }
            }
        } catch { }
    }
}

Sync-ExternalSettings

function Format-IPFilter ([string]$Text) {
    if (-not $Settings.FilterIPAddresses -or [string]::IsNullOrEmpty($Text)) {
        return $Text
    }
    $Masked = [regex]::Replace($Text, '\b(?:\d{1,3}\.){3}\d{1,3}\b', {
        param($Match)
        return ($Match.Value -replace '\d', '#')
    })
    $Masked = [regex]::Replace($Masked, '(?:[0-9a-fA-F]{0,4}:){2,}[0-9a-fA-F:]+', {
        param($Match)
        return ($Match.Value -replace '[0-9a-fA-F]', '#')
    })
    return $Masked
}

# =========================================================================
# 2. PROCESS ENCYCLOPEDIA, SIGNATURE VERIFIER & DECODERS
# =========================================================================
$ProcessExplanations = @{
    "svchost"                   = "Windows Service Host (runs core background system services & networking)"
    "dllhost"                   = "COM Surrogate (hosts background DLL plugins outside of main programs)"
    "conhost"                   = "Console Window Host (attached whenever a command-line tool or script runs)"
    "rundll32"                  = "Windows DLL Runner (executes exported functions inside system DLL libraries)"
    "wmiprvse"                  = "WMI Provider Host (handles background system hardware and OS queries)"
    "taskhostw"                 = "Windows Task Host (executes scheduled background tasks & DLL maintenance)"
    "backgroundTaskHost"        = "UWP Background Task Host (runs background tasks for Store apps)"
    "RuntimeBroker"             = "Runtime Broker (brokers security & file permissions for Store/UWP apps)"
    "SearchProtocolHost"        = "Windows Search Protocol Host (crawls local files for search indexing)"
    "SearchFilterHost"          = "Windows Search Content Filter (reads file text in background for indexing)"
    "SearchIndexer"             = "Windows Search Indexer (maintains the local Windows Search index database)"
    "MoUsoCoreWorker"           = "Windows Update USO Worker (silently checks, downloads, and stages updates)"
    "UsoClient"                 = "Update Session Orchestrator Client (triggers background Windows Update scans)"
    "TiWorker"                  = "Windows Modules Installer Worker (applies Windows updates & servicing)"
    "TrustedInstaller"          = "Windows Module Installer (owns and updates protected Windows OS files)"
    "CompatTelRunner"           = "Microsoft Compatibility Telemetry (collects upgrade & telemetry diagnostics)"
    "audiodg"                   = "Windows Audio Device Graph Isolation (processes audio DSP & effects)"
    "smartscreen"               = "Microsoft Defender SmartScreen (checks reputation of downloaded apps/URLs)"
    "MpCmdRun"                  = "Microsoft Defender CLI (updates virus definitions or triggers background scan)"
    "MsMpEng"                   = "Microsoft Defender Antivirus Engine (real-time malware protection service)"
    "NisSrv"                    = "Microsoft Defender Network Inspection (monitors network traffic patterns)"
    "SecurityHealthService"     = "Windows Security Health Service (monitors Defender, firewall, and device health)"
    "sppsvc"                    = "Software Protection Platform (periodically verifies Windows & Office licensing)"
    "WmiApSrv"                  = "WMI Performance Adapter (collects system performance counter data)"
    "consent"                   = "Windows UAC Prompt (verifies User Account Control administrator elevation)"
    "powershell"                = "Windows PowerShell (automation, scripting & administration shell)"
    "pwsh"                      = "PowerShell Core (cross-platform automation & scripting shell)"
    "cmd"                       = "Windows Command Prompt (executes batch scripts or shell commands)"
    "wscript"                   = "Windows Script Host (executes VBScript / JScript silently in background)"
    "cscript"                   = "Console Script Host (executes command-line VBScript / JScript)"
    "mshta"                     = "Microsoft HTML Application Host (runs .hta / inline scripts)"
    "schtasks"                  = "Task Scheduler CLI (creates, edits, or triggers scheduled tasks)"
    "bitsadmin"                 = "BITS Transfer CLI (manages silent background file downloads/uploads)"
    "msiexec"                   = "Windows Installer (installs, repairs, or updates .msi software packages)"
    "WerFault"                  = "Windows Error Reporting (captures crash dumps and sends error diagnostics)"
    "wermgr"                    = "Windows Error Reporting Manager (uploads queued crash/diagnostic reports)"
    "sihost"                    = "Shell Infrastructure Host (manages Start menu, taskbar & shell visuals)"
    "ctfmon"                    = "CTF Loader (manages keyboard layout, IME & text input services)"
    "fontdrvhost"               = "Usermode Font Driver Host (isolates font rendering for security)"
    "dwm"                       = "Desktop Window Manager (renders hardware-accelerated Windows desktop)"
    "spoolsv"                   = "Print Spooler Service (manages local & network print queues)"
    "dasHost"                   = "Device Association Host (pairs Bluetooth, wireless & PnP devices)"
    "AggregatorHost"            = "Windows Telemetry / Usage Aggregator Host"
    "ShellExperienceHost"       = "Windows Shell Experience Host (Start menu, Action Center & flyouts)"
    "StartMenuExperienceHost"   = "Windows Start Menu Host"
    "Widgets"                   = "Windows Widgets Panel"
    "WidgetService"             = "Windows Widgets Background Data Service"
    "PhoneExperienceHost"       = "Microsoft Phone Link (syncs notifications & calls with phone)"
    "OneDrive"                  = "Microsoft OneDrive (syncs local folders with cloud storage)"
    "FileCoAuth"                = "OneDrive File Co-Authoring Helper"
    "GoogleUpdater"             = "Google Updater (checks and applies silent Chrome/Google updates)"
    "updater"                   = "Background Software Updater (silently checks for software updates)"
    "msedgewebview2"            = "Microsoft Edge WebView2 (embedded Chromium browser engine inside apps)"
    "steamwebhelper"            = "Steam Embedded Browser & Background Helper"
    "nvcontainer"               = "NVIDIA Container (manages GPU driver telemetry, overlay & updates)"
    "Aggregator"                = "Background Telemetry / System Aggregator"
    "csrss"                     = "Client/Server Runtime Subsystem (critical core Windows session process)"
    "lsass"                     = "Local Security Authority (handles Windows logins, credentials & tokens)"
    "services"                  = "Windows Service Control Manager (starts, stops & hosts Windows services)"
    "wininit"                   = "Windows Start-Up Application (initializes core system user-mode services)"
    "smss"                      = "Windows Session Manager Subsystem (creates user sessions at boot)"
}

$script:SignatureCache = @{}
$script:PidMetaCache   = @{}
function Get-PublisherInfo ([string]$ExePath, [string]$FallbackName = "") {
    if ([string]::IsNullOrWhiteSpace($ExePath)) {
        $clean = ($FallbackName -replace '\.exe$','').Trim()
        if ($clean -and -not ($ProcessExplanations.ContainsKey($clean) -or $clean -in @("System","Registry","Idle","Memory Compression","dwm","audiodg","fontdrvhost","SecurityHealthService","NisSrv","MsMpEng","SearchHost"))) {
            return @{ Publisher = "Protected / System Process"; Signed = $true; IsMicrosoft = $false }
        }
        return @{ Publisher = "Protected / System"; Signed = $true; IsMicrosoft = $true }
    }
    if ($script:SignatureCache.ContainsKey($ExePath)) {
        return $script:SignatureCache[$ExePath]
    }
    $info = @{ Publisher = "Unsigned / Unverified"; Signed = $false; IsMicrosoft = $false }
    try {
        if (Test-Path -LiteralPath $ExePath) {
            $subj = $null
            $verified = $false
            try {
                $cert = [System.Security.Cryptography.X509Certificates.X509Certificate]::CreateFromSignedFile($ExePath)
                if ($cert) {
                    $subj = $cert.Subject
                    $verified = $true
                }
            } catch {
                # Catalog-signed Windows binaries (System32/WinSxS) don't embed certs in PE; verify via Get-AuthenticodeSignature
                $sig = Get-AuthenticodeSignature -LiteralPath $ExePath -ErrorAction SilentlyContinue
                if ($sig -and $sig.Status -eq 'Valid' -and $sig.SignerCertificate) {
                    $subj = $sig.SignerCertificate.Subject
                    $verified = $true
                } elseif ($sig) {
                    $fvi = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($ExePath)
                    $comp = if ($fvi.CompanyName) { " ($($fvi.CompanyName))" } else { "" }
                    $info = @{ Publisher = "Unverified: $($sig.Status)$comp"; Signed = $false; IsMicrosoft = $false }
                }
            }

            if ($verified -and $subj) {
                $pub = $subj
                if ($subj -match 'O="([^"]+)"') { $pub = $Matches[1] }
                elseif ($subj -match 'O=([^,]+)') { $pub = $Matches[1].Trim() }
                elseif ($subj -match 'CN="([^"]+)"') { $pub = $Matches[1] }
                elseif ($subj -match 'CN=([^,]+)') { $pub = $Matches[1].Trim() }

                $isMs = ($subj -match 'Microsoft')
                $info = @{ Publisher = $pub; Signed = $true; IsMicrosoft = $isMs }
            }
        }
    } catch { }
    $script:SignatureCache[$ExePath] = $info
    return $info
}

function Get-ProcessPathAndTrust ([int]$TargetPid, [string]$ProcName) {
    $clean = ($ProcName -replace '\.exe$','').Trim()
    $key = "$TargetPid-$clean"
    if ($TargetPid -gt 0 -and $script:PidMetaCache.ContainsKey($key)) {
        return $script:PidMetaCache[$key]
    }
    $exePath = ""
    if ($TargetPid -gt 4) {
        try {
            $proc = Get-Process -Id $TargetPid -ErrorAction SilentlyContinue
            if ($proc -and $proc.Path) { $exePath = [string]$proc.Path }
        } catch { }
    }
    $pubInfo = Get-PublisherInfo -ExePath $exePath -FallbackName $clean
    $meta = @{ Path = $exePath; Publisher = $pubInfo.Publisher; Signed = $pubInfo.Signed }
    if ($TargetPid -gt 0) {
        $script:PidMetaCache[$key] = $meta
        if ($script:PidMetaCache.Count -gt 3000) { $script:PidMetaCache.Clear() }
    }
    return $meta
}

function Get-ProcessFriendlyDescription ([string]$ProcName, [bool]$IsHidden, [string]$ServiceDesc) {
    $Clean = ($ProcName -replace '\.exe$','').Trim()
    if (-not [string]::IsNullOrWhiteSpace($ServiceDesc)) {
        return "Hosts Windows Service(s): $ServiceDesc"
    }
    if ($ProcessExplanations.ContainsKey($Clean)) {
        return $ProcessExplanations[$Clean]
    }
    if ($IsHidden) {
        return "Windowless background process running silently without a taskbar window"
    }
    return "Desktop application process"
}

function Expand-DecodedCommandLine ([string]$CmdLine) {
    if ([string]::IsNullOrWhiteSpace($CmdLine)) { return "" }
    $trimmed = $CmdLine.Trim()
    if ($trimmed -match '(?i)(?:^|\s)-(?:enc|encodedcommand|en|ec)\s+([A-Za-z0-9+/=]{12,})') {
        $b64 = $Matches[1]
        try {
            $bytes = [System.Convert]::FromBase64String($b64)
            $decoded = [System.Text.Encoding]::Unicode.GetString($bytes).Trim()
            if (-not [string]::IsNullOrWhiteSpace($decoded)) {
                if ($decoded.Length -gt 240) { $decoded = $decoded.Substring(0, 240) + "..." }
                return "$trimmed  [Decoded Base64: $decoded]"
            }
        } catch { }
    }
    return $trimmed
}

function Get-PortMeaning ([int]$Port) {
    switch ($Port) {
        21   { return "FTP File Transfer (Port 21)" }
        22   { return "SSH Remote Shell (Port 22)" }
        23   { return "Telnet Unencrypted Shell (Port 23)" }
        25   { return "SMTP Mail (Port 25)" }
        53   { return "DNS Lookup (Port 53)" }
        80   { return "HTTP Unencrypted Web (Port 80)" }
        123  { return "NTP Time Sync (Port 123)" }
        443  { return "HTTPS Encrypted Traffic (Port 443)" }
        445  { return "SMB Windows File Sharing (Port 445)" }
        587  { return "SMTP Secure Mail (Port 587)" }
        853  { return "DNS-over-TLS (Port 853)" }
        1433 { return "SQL Server (Port 1433)" }
        3389 { return "Remote Desktop RDP (Port 3389)" }
        5228 { return "Push Notification Channel (Port 5228)" }
        5985 { return "WinRM Remote PowerShell HTTP (Port 5985)" }
        5986 { return "WinRM Remote PowerShell HTTPS (Port 5986)" }
        8080 { return "Alt HTTP / Proxy (Port 8080)" }
        8443 { return "Alt HTTPS (Port 8443)" }
        default { return "TCP Port $Port" }
    }
}

# =========================================================================
# 3. FAST NETWORK SNAPSHOT PARSER (netstat -ano)
# =========================================================================
function Get-FastNetSnapshot {
    $established = New-Object System.Collections.ArrayList
    $listening   = New-Object System.Collections.ArrayList

    $rawLines = & netstat.exe -ano 2>$null
    foreach ($line in $rawLines) {
        $t = $line.Trim()
        if ($t -match '^(TCP)\s+(\S+)\s+(\S+)\s+(ESTABLISHED|SYN_SENT|LISTENING)\s+(\d+)$') {
            $localStr  = $Matches[2]
            $remoteStr = $Matches[3]
            $state     = $Matches[4]
            $ownerPid  = [int]$Matches[5]

            $localIp = $localStr; $localPort = 0
            if ($localStr -match '^\[([^\]]+)\]:(\d+)$') { $localIp = $Matches[1]; $localPort = [int]$Matches[2] }
            elseif ($localStr -match '^(.+):(\d+)$') { $localIp = $Matches[1]; $localPort = [int]$Matches[2] }

            $remIp = $remoteStr; $remPort = 0
            if ($remoteStr -match '^\[([^\]]+)\]:(\d+)$') { $remIp = $Matches[1]; $remPort = [int]$Matches[2] }
            elseif ($remoteStr -match '^(.+):(\d+)$') { $remIp = $Matches[1]; $remPort = [int]$Matches[2] }

            if ($state -eq 'LISTENING') {
                [void]$listening.Add(@{
                    Pid = $ownerPid; LocalAddress = $localIp; LocalPort = $localPort; LocalEndpoint = $localStr
                })
            } else {
                [void]$established.Add(@{
                    Pid = $ownerPid; LocalAddress = $localIp; LocalPort = $localPort; LocalEndpoint = $localStr
                    RemoteAddress = $remIp; RemotePort = $remPort; RemoteEndpoint = $remoteStr; State = $state
                })
            }
        }
    }
    return @{ Established = $established; Listening = $listening }
}

# =========================================================================
# 4. EVENT EMITTER (RAW JSON TO GUI, PRIVACY-MASKED TO LOCAL DISK LOG)
# =========================================================================
function Emit-ActivityEvent {
    param(
        [string]$Category,        # HIDDEN, NETWORK, DNS, APP, WINDOW, PRIVACY, TASK, SERVICE, SECURITY, SYSTEM
        [string]$Badge,
        [string]$Title,
        [string]$Subtitle,
        [string]$Details,
        [string]$Severity = "Info",
        [int]$ProcessId = 0,
        [string]$ProcessName = "",
        [string]$ProcessPath = "",
        [string]$ParentChain = "",
        [string]$CommandLine = "",
        [string]$Publisher = "",
        [bool]$IsSigned = $true,
        [string]$RemoteIp = "",
        [int]$RemotePort = 0,
        [string]$ResolvedHost = ""
    )

    $Now = Get-Date
    $TimeFull = $Now.ToString("yyyy-MM-dd HH:mm:ss")
    $TimeShort = $Now.ToString("HH:mm:ss")

    if ($GuiStream) {
        # Send UNMASKED values to GUI so the interactive Mask IPs switch can reveal/mask live
        $Payload = @{
            time         = $TimeShort
            fullTime     = $TimeFull
            category     = $Category
            badge        = $Badge
            title        = $Title
            subtitle     = $Subtitle
            details      = $Details
            severity     = $Severity
            pid          = $ProcessId
            processName  = $ProcessName
            processPath  = $ProcessPath
            parentChain  = $ParentChain
            commandLine  = $CommandLine
            publisher    = $Publisher
            isSigned     = $IsSigned
            remoteIp     = $RemoteIp
            remotePort   = $RemotePort
            resolvedHost = $ResolvedHost
        } | ConvertTo-Json -Compress
        [Console]::Out.WriteLine("ANGEL_EVENT|$Payload")
        [Console]::Out.Flush()
    } else {
        $SafeTitle    = Format-IPFilter $Title
        $SafeSubtitle = Format-IPFilter $Subtitle
        $Color = switch ($Category) {
            "HIDDEN"   { "Yellow" }
            "APP"      { "Green" }
            "WINDOW"   { "Cyan" }
            "NETWORK"  { "DarkYellow" }
            "DNS"      { "Magenta" }
            "PRIVACY"  { "Red" }
            "TASK"     { "Blue" }
            "SERVICE"  { "Blue" }
            "SECURITY" { "Red" }
            default    { "Gray" }
        }
        Write-Host "[$TimeShort] " -NoNewline -ForegroundColor DarkGray
        Write-Host "[$($Badge.PadRight(13))] " -NoNewline -ForegroundColor $Color
        Write-Host "$SafeTitle " -NoNewline -ForegroundColor White
        Write-Host "- $SafeSubtitle" -ForegroundColor Gray
    }
}

# =========================================================================
# 5. HARDWARE PRIVACY MONITOR (MIC, WEBCAM, LOCATION via ConsentStore)
# =========================================================================
$script:ConsentState = @{}
function Get-HardwarePrivacyEntries ([switch]$EmitChanges) {
    $entries = New-Object System.Collections.ArrayList
    $caps = @(
        @{ Key = "microphone"; Label = "Microphone" },
        @{ Key = "webcam";     Label = "Webcam" },
        @{ Key = "location";   Label = "Location" }
    )

    foreach ($cap in $caps) {
        $basePath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\$($cap.Key)"
        if (-not (Test-Path $basePath)) { continue }

        $subItems = New-Object System.Collections.ArrayList
        foreach ($item in (Get-ChildItem $basePath -ErrorAction SilentlyContinue)) {
            if ($item.PSChildName -eq "NonPackaged") {
                foreach ($np in (Get-ChildItem $item.PSPath -ErrorAction SilentlyContinue)) {
                    [void]$subItems.Add(@{ Item = $np; IsNonPackaged = $true })
                }
            } else {
                [void]$subItems.Add(@{ Item = $item; IsNonPackaged = $false })
            }
        }

        foreach ($entry in $subItems) {
            $regItem = $entry.Item
            $props = Get-ItemProperty $regItem.PSPath -ErrorAction SilentlyContinue
            if (-not $props) { continue }

            $startFt = 0L; $stopFt = 0L
            try { if ($props.LastUsedTimeStart) { $startFt = [long]$props.LastUsedTimeStart } } catch {}
            try { if ($props.LastUsedTimeStop)  { $stopFt  = [long]$props.LastUsedTimeStop  } } catch {}
            if ($startFt -le 0) { continue }

            $rawName = $regItem.PSChildName
            $fullPath = ""
            $appName = $rawName
            if ($entry.IsNonPackaged) {
                $fullPath = $rawName -replace '#', '\'
                $appName  = [System.IO.Path]::GetFileName($fullPath)
            } else {
                $appName = ($rawName -split '_')[0]
            }

            $isActiveNow = ($stopFt -eq 0 -or $stopFt -lt $startFt)
            $startTimeStr = [DateTime]::FromFileTime($startFt).ToString("yyyy-MM-dd HH:mm:ss")
            $stopTimeStr  = if ($isActiveNow) { "ACTIVE RIGHT NOW" } else { [DateTime]::FromFileTime($stopFt).ToString("yyyy-MM-dd HH:mm:ss") }
            $durationStr  = if ($isActiveNow) {
                "In use right now"
            } else {
                $span = [DateTime]::FromFileTime($stopFt) - [DateTime]::FromFileTime($startFt)
                if ($span.TotalSeconds -lt 1) { "< 1s" }
                elseif ($span.TotalMinutes -lt 1) { "$([math]::Round($span.TotalSeconds))s" }
                else { "$([math]::Round($span.TotalMinutes, 1))m" }
            }

            $stateKey = "$($cap.Key)|$rawName"
            $prev = $script:ConsentState[$stateKey]
            $script:ConsentState[$stateKey] = @{ Start = $startFt; Stop = $stopFt; Active = $isActiveNow }

            if ($EmitChanges -and $prev) {
                $privPub = if ($entry.IsNonPackaged -and $fullPath) { Get-PublisherInfo -ExePath $fullPath -FallbackName $appName } else { @{ Publisher = "Microsoft Store / UWP App"; Signed = $true } }
                if (-not $prev.Active -and $isActiveNow) {
                    $badge = switch ($cap.Key) { "microphone" { "MIC ACTIVE" } "webcam" { "CAM ACTIVE" } default { "LOC ACTIVE" } }
                    Emit-ActivityEvent -Category "PRIVACY" -Badge $badge `
                        -Title "$appName started using your $($cap.Label)" `
                        -Subtitle "Windows recorded active $($cap.Label) hardware access ($appName)" `
                        -Details "Started: $startTimeStr | Path: $(if ($fullPath) { $fullPath } else { $rawName })" `
                        -Severity "Warning" `
                        -ProcessName $appName -ProcessPath $fullPath `
                        -Publisher $privPub.Publisher -IsSigned $privPub.Signed
                } elseif ($prev.Start -ne $startFt -and -not $isActiveNow) {
                    $badge = switch ($cap.Key) { "microphone" { "MIC ACCESS" } "webcam" { "CAM ACCESS" } default { "LOC ACCESS" } }
                    Emit-ActivityEvent -Category "PRIVACY" -Badge $badge `
                        -Title "$appName accessed your $($cap.Label) ($durationStr)" `
                        -Subtitle "Brief or completed $($cap.Label) access detected in Windows privacy registry" `
                        -Details "Window: $startTimeStr -> $stopTimeStr | Path: $(if ($fullPath) { $fullPath } else { $rawName })" `
                        -Severity "Warning" `
                        -ProcessName $appName -ProcessPath $fullPath `
                        -Publisher $privPub.Publisher -IsSigned $privPub.Signed
                } elseif ($prev.Active -and -not $isActiveNow) {
                    $badge = switch ($cap.Key) { "microphone" { "MIC STOPPED" } "webcam" { "CAM STOPPED" } default { "LOC STOPPED" } }
                    Emit-ActivityEvent -Category "PRIVACY" -Badge $badge `
                        -Title "$appName stopped using your $($cap.Label) ($durationStr)" `
                        -Subtitle "Hardware access ended cleanly" `
                        -Details "Ended: $stopTimeStr | Path: $(if ($fullPath) { $fullPath } else { $rawName })" `
                        -Severity "Info" `
                        -ProcessName $appName -ProcessPath $fullPath `
                        -Publisher $privPub.Publisher -IsSigned $privPub.Signed
                }
            } elseif ($EmitChanges -and -not $prev) {
                $privPub = if ($entry.IsNonPackaged -and $fullPath) { Get-PublisherInfo -ExePath $fullPath -FallbackName $appName } else { @{ Publisher = "Microsoft Store / UWP App"; Signed = $true } }
                $badge = switch ($cap.Key) { "microphone" { "MIC ACCESS" } "webcam" { "CAM ACCESS" } default { "LOC ACCESS" } }
                Emit-ActivityEvent -Category "PRIVACY" -Badge $badge `
                    -Title "$appName accessed your $($cap.Label)" `
                    -Subtitle "New application recorded accessing $($cap.Label)" `
                    -Details "Time: $startTimeStr | Status: $stopTimeStr | Path: $(if ($fullPath) { $fullPath } else { $rawName })" `
                    -Severity "Warning" `
                    -ProcessName $appName -ProcessPath $fullPath `
                    -Publisher $privPub.Publisher -IsSigned $privPub.Signed
            }

            [void]$entries.Add(@{
                capability = $cap.Label
                appName    = $appName
                appPath    = if ($fullPath) { $fullPath } else { $rawName }
                isActive   = $isActiveNow
                startTime  = $startTimeStr
                stopTime   = $stopTimeStr
                duration   = $durationStr
                sortTick   = $startFt
            })
        }
    }

    $sorted = @($entries | Sort-Object @{Expression={ $_.isActive }; Descending=$true}, @{Expression={ $_.sortTick }; Descending=$true} | Select-Object -First 35)
    return $sorted
}

# =========================================================================
# 6. SERVICE PID MAPPER & FULL STRUCTURED SNAPSHOT EMITTER
# =========================================================================
$script:ServicePidMap = @{}
function Refresh-ServicePidMap {
    $map = @{}
    foreach ($s in (Get-CimInstance Win32_Service -Filter "ProcessId > 0")) {
        $svcPid = [int]$s.ProcessId
        if (-not $map.ContainsKey($svcPid)) {
            $map[$svcPid] = New-Object System.Collections.ArrayList
        }
        [void]$map[$svcPid].Add("$($s.Name) ($($s.DisplayName))")
    }
    $script:ServicePidMap = $map
}

function Get-ServiceLabelForPid ([int]$TargetPid) {
    if ($script:ServicePidMap.ContainsKey($TargetPid)) {
        $list = $script:ServicePidMap[$TargetPid]
        if ($list.Count -le 2) { return ($list -join "; ") }
        return "$($list[0]); $($list[1]) (+$($list.Count - 2) more)"
    }
    return ""
}

$script:IpToDomainMap = @{}
function Update-DnsDomainMap {
    foreach ($d in (Get-DnsClientCache)) {
        if ($d.Entry -and $d.Data) {
            $script:IpToDomainMap[$d.Data] = $d.Entry
        }
    }
}

$script:SessionFileDrops = New-Object System.Collections.ArrayList

function Emit-FullSystemSnapshot {
    param(
        [hashtable]$ProcSnapshot,
        $NetSnap,
        $PrivacyEntries,
        $AllTasks
    )
    if (-not $GuiStream) { return }

    # Map CIM info for hidden processes
    $cimByPid = @{}
    foreach ($c in (Get-CimInstance Win32_Process | Select-Object ProcessId, ParentProcessId, Name, ExecutablePath, CommandLine, WorkingSetSize)) {
        $cimByPid[[int]$c.ProcessId] = $c
    }

    # Count connections per PID
    $connByPid = @{}
    $connList = New-Object System.Collections.ArrayList
    foreach ($c in $NetSnap.Established) {
        if ($c.RemoteAddress -match '^(127\.|0\.|::1|fe80:|10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[0-1])\.|fc00:|fd00:)') {
            continue
        }
        if (-not $connByPid.ContainsKey($c.Pid)) { $connByPid[$c.Pid] = New-Object System.Collections.ArrayList }
        [void]$connByPid[$c.Pid].Add($c.RemoteEndpoint)

        $pObj = $ProcSnapshot[$c.Pid]
        $cimObj = $cimByPid[$c.Pid]
        $pName = if ($pObj) { $pObj.Name } elseif ($cimObj) { $cimObj.Name -replace '\.exe$','' } else { "System" }
        $pPath = if ($cimObj -and $cimObj.ExecutablePath) { $cimObj.ExecutablePath } else { "" }
        $pubInfo = Get-PublisherInfo $pPath
        $svcLabel = Get-ServiceLabelForPid $c.Pid
        $isHidden = ($null -eq $pObj -or $pObj.Handle -eq 0 -or [string]::IsNullOrWhiteSpace($pObj.Title))
        $resolvedDomain = if ($script:IpToDomainMap.ContainsKey($c.RemoteAddress)) { $script:IpToDomainMap[$c.RemoteAddress] } else { "" }

        [void]$connList.Add(@{
            pid           = $c.Pid
            processName   = "$pName.exe"
            serviceLabel  = $svcLabel
            localEndpoint = $c.LocalEndpoint
            remoteEndpoint= $c.RemoteEndpoint
            remoteIp      = $c.RemoteAddress
            remotePort    = $c.RemotePort
            state         = $c.State
            portMeaning   = (Get-PortMeaning $c.RemotePort)
            isHidden      = $isHidden
            publisher     = $pubInfo.Publisher
            isSigned      = $pubInfo.Signed
            resolvedHost  = $resolvedDomain
            processPath   = $pPath
        })
    }

    $listenList = New-Object System.Collections.ArrayList
    $listenSeenSet = New-Object System.Collections.Generic.HashSet[string]
    foreach ($l in $NetSnap.Listening) {
        $lk = "$($l.Pid)|$($l.LocalPort)|$($l.LocalAddress)"
        if (-not $listenSeenSet.Add($lk)) { continue }
        $pObj = $ProcSnapshot[$l.Pid]
        $cimObj = $cimByPid[$l.Pid]
        $pName = if ($pObj) { $pObj.Name } elseif ($cimObj) { $cimObj.Name -replace '\.exe$','' } else { "System" }
        $pPath = if ($cimObj -and $cimObj.ExecutablePath) { $cimObj.ExecutablePath } else { "" }
        $pubInfo = Get-PublisherInfo $pPath
        $svcLabel = Get-ServiceLabelForPid $l.Pid
        $isHidden = ($null -eq $pObj -or $pObj.Handle -eq 0 -or [string]::IsNullOrWhiteSpace($pObj.Title))

        [void]$listenList.Add(@{
            pid          = $l.Pid
            processName  = "$pName.exe"
            serviceLabel = $svcLabel
            localAddress = $l.LocalAddress
            localPort    = $l.LocalPort
            portMeaning  = (Get-PortMeaning $l.LocalPort)
            isHidden     = $isHidden
            publisher    = $pubInfo.Publisher
            isSigned     = $pubInfo.Signed
            processPath  = $pPath
        })
    }

    # Hidden background processes (windowless)
    $hiddenList = New-Object System.Collections.ArrayList
    foreach ($kv in $ProcSnapshot.GetEnumerator()) {
        $procPid = [int]$kv.Key
        $pInfo = $kv.Value
        $hasWindow = ($pInfo.Handle -ne 0 -and -not [string]::IsNullOrWhiteSpace($pInfo.Title))
        if ($hasWindow) { continue }

        $cimObj = $cimByPid[$procPid]
        $pPath = if ($cimObj -and $cimObj.ExecutablePath) { $cimObj.ExecutablePath } else { "" }
        $pubInfo = Get-PublisherInfo $pPath
        $svcLabel = Get-ServiceLabelForPid $procPid

        $parentPid = if ($cimObj) { [int]$cimObj.ParentProcessId } else { 0 }
        $parentName = if ($parentPid -and $ProcSnapshot.ContainsKey($parentPid)) {
            "$($ProcSnapshot[$parentPid].Name).exe"
        } elseif ($parentPid -and $cimByPid.ContainsKey($parentPid)) {
            $cimByPid[$parentPid].Name
        } else { "System" }

        $cmd = if ($cimObj -and $cimObj.CommandLine) {
            Expand-DecodedCommandLine $cimObj.CommandLine
        } elseif (-not [string]::IsNullOrWhiteSpace($pPath)) {
            $pPath
        } elseif (-not [string]::IsNullOrWhiteSpace($svcLabel)) {
            "Protected Windows Service Host ($svcLabel)"
        } else {
            "Protected System Process (Run as Admin to read full command line)"
        }

        $memMb = if ($cimObj -and $cimObj.WorkingSetSize) { [math]::Round($cimObj.WorkingSetSize / 1MB, 1) } else { 0.0 }
        $eps = if ($connByPid.ContainsKey($procPid)) { @($connByPid[$procPid] | Select-Object -Unique) } else { @() }

        [void]$hiddenList.Add(@{
            pid          = $procPid
            processName  = "$($pInfo.Name).exe"
            parentName   = "$parentName (PID $parentPid)"
            serviceLabel = $svcLabel
            role         = (Get-ProcessFriendlyDescription -ProcName $pInfo.Name -IsHidden $true -ServiceDesc $svcLabel)
            publisher    = $pubInfo.Publisher
            isSigned     = $pubInfo.Signed
            isMicrosoft  = $pubInfo.IsMicrosoft
            memoryMb     = $memMb
            connCount    = $eps.Count
            endpoints    = ($eps | Select-Object -First 4) -join ", "
            processPath  = $pPath
            commandLine  = $cmd
            sortScore    = ($eps.Count * 1000) + $(if (-not $pubInfo.Signed) { 500 } else { 0 }) + $(if (-not $pubInfo.IsMicrosoft) { 100 } else { 0 }) + $memMb
        })
    }

    $sortedHidden = @($hiddenList | Sort-Object @{Expression={ $_.sortScore }; Descending=$true} | Select-Object -First 85)

    # Startup items (HKCU Run, HKLM Run, Startup Folder)
    $startupItems = New-Object System.Collections.ArrayList
    $regLocations = @(
        @{ Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"; Label = "HKCU Run" },
        @{ Path = "HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce"; Label = "HKCU RunOnce" },
        @{ Path = "HKLM:\Software\Microsoft\Windows\CurrentVersion\Run"; Label = "HKLM Run" },
        @{ Path = "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"; Label = "HKLM WOW64" }
    )
    foreach ($loc in $regLocations) {
        if (Test-Path $loc.Path) {
            $props = Get-ItemProperty $loc.Path
            foreach ($prop in $props.PSObject.Properties) {
                if ($prop.Name -notlike "PS*") {
                    $valStr = [string]$prop.Value
                    $exeGuess = ""
                    if ($valStr -match '^\s*"([^"]+)"') { $exeGuess = $Matches[1] }
                    elseif ($valStr -match '^\s*([^\s]+\.exe)') { $exeGuess = $Matches[1] }
                    $pubInfo = Get-PublisherInfo $exeGuess
                    [void]$startupItems.Add(@{
                        kind        = $loc.Label
                        name        = $prop.Name
                        command     = $valStr
                        publisher   = if ($exeGuess) { $pubInfo.Publisher } else { "Registry Command" }
                        isSigned    = $pubInfo.Signed
                        state       = "Enabled"
                        description = "Auto-starts at Windows login from $($loc.Label)"
                    })
                }
            }
        }
    }

    $startupDirs = @(
        @{ Path = [Environment]::GetFolderPath('Startup'); Label = "User Startup Folder" },
        @{ Path = [Environment]::GetFolderPath('CommonStartup'); Label = "All-Users Startup Folder" }
    )
    foreach ($sd in $startupDirs) {
        if ($sd.Path -and (Test-Path $sd.Path)) {
            foreach ($f in (Get-ChildItem $sd.Path -File -ErrorAction SilentlyContinue)) {
                if ($f.Name -eq "desktop.ini") { continue }
                [void]$startupItems.Add(@{
                    kind        = $sd.Label
                    name        = $f.Name
                    command     = $f.FullName
                    publisher   = "Startup Shortcut / Script"
                    isSigned    = $true
                    state       = "Enabled"
                    description = "Launches from $($sd.Label)"
                })
            }
        }
    }

    # Scheduled Tasks (Running or notable active non-disabled tasks)
    $taskRows = New-Object System.Collections.ArrayList
    $running = @($AllTasks | Where-Object { $_.State -eq 'Running' })
    foreach ($t in ($running | Select-Object -First 35)) {
        [void]$taskRows.Add(@{
            kind        = "Scheduled Task"
            name        = $t.TaskName
            command     = "$($t.TaskPath)$($t.TaskName)"
            publisher   = if ($t.Author) { $t.Author } else { "Windows Task Scheduler" }
            isSigned    = $true
            state       = "RUNNING NOW"
            description = if ($t.Description) { $t.Description } else { "Background task running via Windows Task Scheduler" }
        })
    }

    $snapshotObj = @{
        hiddenCount     = $hiddenList.Count
        hiddenProcesses = @($sortedHidden)
        connections     = @($connList | Select-Object -First 100)
        listeningPorts  = @($listenList | Sort-Object { $_.localPort } | Select-Object -First 80)
        privacyItems    = @($PrivacyEntries)
        startupItems    = @($startupItems)
        runningTasks    = @($taskRows)
        fileDrops       = @($script:SessionFileDrops)
    }

    $json = $snapshotObj | ConvertTo-Json -Depth 5 -Compress
    [Console]::Out.WriteLine("ANGEL_SNAPSHOT|$json")
    [Console]::Out.Flush()
}

# =========================================================================
# 7. FAST INITIALIZATION (< 0.5s to ENGINE READY, then async deep baseline)
# =========================================================================
$SelfPid = $PID
$ParentSelfPid = [int](Get-CimInstance Win32_Process -Filter "ProcessId = $PID").ParentProcessId

$Procs = @{}
foreach ($p in (Get-Process)) {
    $Procs[$p.Id] = @{
        Name   = $p.ProcessName
        Title  = $p.MainWindowTitle
        Handle = $p.MainWindowHandle
    }
}

$InitialNet = Get-FastNetSnapshot
$NetSeen = @{}
$ListenSeen = @{}
foreach ($c in $InitialNet.Established) {
    $NetSeen["$($c.Pid)-$($c.RemoteEndpoint)"] = $true
}
foreach ($l in $InitialNet.Listening) {
    $ListenSeen["$($l.Pid)-$($l.LocalEndpoint)"] = $true
}

$WatchDirs = @(
    $env:TEMP,
    (Join-Path $env:USERPROFILE "Downloads")
) | Where-Object { Test-Path $_ }

$SeenFiles = @{}
foreach ($dir in $WatchDirs) {
    foreach ($f in (Get-ChildItem -Path $dir -File -ErrorAction SilentlyContinue)) {
        $SeenFiles[$f.FullName] = $true
    }
}

$StartupSnapshot = @{}
foreach ($rk in @("HKCU:\Software\Microsoft\Windows\CurrentVersion\Run", "HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce")) {
    if (Test-Path $rk) {
        $Props = Get-ItemProperty -Path $rk
        foreach ($p in $Props.PSObject.Properties) {
            if ($p.Name -notlike "PS*") {
                $StartupSnapshot["$rk|$($p.Name)"] = [string]$p.Value
            }
        }
    }
}

$InitialPrivacy = Get-HardwarePrivacyEntries
$IsElevated = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

Emit-ActivityEvent -Category "SYSTEM" -Badge "ENGINE READY" `
    -Title "PowerShell Deep Telemetry Engine online ($($Procs.Count) active processes indexed)" `
    -Subtitle "Monitoring windowless background spawns, Mic/Webcam/Location privacy, sockets, DNS, tasks & persistence ($(if ($IsElevated) { 'Elevated Admin' } else { 'Standard Mode' }))." `
    -Details "Privacy Mode: 100% In-Memory (zero activity logs written to disk)" `
    -Severity "Success" `
    -Publisher "Angel Core Logger"

# Populate heavy baseline maps immediately after ENGINE READY is already visible in the UI
Refresh-ServicePidMap
Update-DnsDomainMap

$Services = @{}
foreach ($s in (Get-Service)) {
    $Services[$s.Name] = @{
        Status      = [string]$s.Status
        DisplayName = $s.DisplayName
    }
}

$AllTasks = @(Get-ScheduledTask)
$Tasks = @{}
foreach ($t in $AllTasks) {
    $Tasks["$($t.TaskPath)$($t.TaskName)"] = [string]$t.State
}

$DnsSeen = @{}
foreach ($d in (Get-DnsClientCache)) {
    if ($d.Entry) { $DnsSeen[$d.Entry] = $true }
}

$RunningTasksNow = @($AllTasks | Where-Object { $_.State -eq 'Running' })
if ($RunningTasksNow.Count -gt 0) {
    $SampleNames = ($RunningTasksNow | Select-Object -First 4 -ExpandProperty TaskName) -join ", "
    Emit-ActivityEvent -Category "TASK" -Badge "BG TASKS" `
        -Title "$($RunningTasksNow.Count) Windows Scheduled Tasks are running silently right now" `
        -Subtitle "Active background tasks include: $SampleNames (check 'Startup & Tasks' tab for full details)" `
        -Details "Task Scheduler baseline scan" `
        -Severity "Hidden" `
        -Publisher "Windows Scheduler" -IsSigned $true
}

# Emit initial snapshot so all 4 tabs populate right away
Emit-FullSystemSnapshot -ProcSnapshot $Procs -NetSnap $InitialNet -PrivacyEntries $InitialPrivacy -AllTasks $AllTasks

# =========================================================================
# 8. FAST REAL-TIME MONITORING LOOP
# =========================================================================
$LoopCounter = 0
$ParentGuiPid = 0
if ($env:ANGEL_PARENT_PID) { [void][int]::TryParse($env:ANGEL_PARENT_PID, [ref]$ParentGuiPid) }

while ($true) {
    if ($ParentGuiPid -gt 0) {
        if (-not (Get-Process -Id $ParentGuiPid -ErrorAction SilentlyContinue)) { break }
    }
    $LoopCounter++
    Sync-ExternalSettings

    # Check if GUI requested an immediate Deep X-Ray snapshot
    $ForceSnapshot = $false
    if (Test-Path $ScanTriggerPath) {
        Remove-Item $ScanTriggerPath -Force -ErrorAction SilentlyContinue
        $ForceSnapshot = $true
        Refresh-ServicePidMap
        Update-DnsDomainMap
        $AllTasks = @(Get-ScheduledTask)
    }

    # --- A. Process Spawns, Hidden Background Processes & Active Window Titles ---
    $CurrentProcs = @{}
    $NewPids = New-Object System.Collections.Generic.List[int]

    foreach ($p in (Get-Process)) {
        if ($p.Id -eq $SelfPid -or $p.Id -eq $ParentSelfPid) { continue }
        if ($Settings.ExcludedProcesses -contains $p.ProcessName) { continue }

        $CurrentProcs[$p.Id] = @{
            Name   = $p.ProcessName
            Title  = $p.MainWindowTitle
            Handle = $p.MainWindowHandle
        }

        if (-not $Procs.ContainsKey($p.Id)) {
            $NewPids.Add($p.Id)
        }
        elseif ($Settings.LogAppsAndWindows -and $p.MainWindowTitle -and $Procs[$p.Id].Title -ne $p.MainWindowTitle) {
            $wMeta = Get-ProcessPathAndTrust $p.Id $p.ProcessName
            Emit-ActivityEvent -Category "WINDOW" -Badge "ACTIVE TAB" `
                -Title "$($p.ProcessName).exe switched to '$($p.MainWindowTitle)'" `
                -Subtitle "Active window or browser tab title changed" `
                -Details "PID: $($p.Id) | Process: $($p.ProcessName).exe" `
                -Severity "Info" `
                -ProcessId $p.Id -ProcessName "$($p.ProcessName).exe" -ProcessPath $wMeta.Path `
                -Publisher $wMeta.Publisher -IsSigned $wMeta.Signed
        }
    }

    if ($NewPids.Count -gt 0 -and ($Settings.LogAppsAndWindows -or ($Settings.DeepBackgroundMode -and $Settings.LogHiddenProcesses))) {
        $CimMap = @{}
        foreach ($cimObj in (Get-CimInstance Win32_Process | Select-Object ProcessId, ParentProcessId, Name, ExecutablePath, CommandLine)) {
            $CimMap[[int]$cimObj.ProcessId] = $cimObj
        }
        if ($NewPids | Where-Object { $CurrentProcs[$_].Name -eq "svchost" }) {
            Refresh-ServicePidMap
        }

        foreach ($newId in $NewPids) {
            $pInfo = $CurrentProcs[$newId]
            $pName = $pInfo.Name
            $hasWindow = ($pInfo.Handle -ne 0 -and -not [string]::IsNullOrWhiteSpace($pInfo.Title))
            $cim = $CimMap[$newId]

            $parentPid = if ($cim) { [int]$cim.ParentProcessId } else { 0 }
            $parentName = if ($parentPid -and $CurrentProcs.ContainsKey($parentPid)) {
                "$($CurrentProcs[$parentPid].Name).exe"
            } elseif ($parentPid -and $Procs.ContainsKey($parentPid)) {
                "$($Procs[$parentPid].Name).exe"
            } elseif ($cim -and $CimMap.ContainsKey($parentPid)) {
                $CimMap[$parentPid].Name
            } else {
                "System"
            }

            $exePath = if ($cim -and $cim.ExecutablePath) { $cim.ExecutablePath } else { "" }
            $pubInfo = Get-PublisherInfo -ExePath $exePath -FallbackName $pName
            $script:PidMetaCache["$newId-$pName"] = @{ Path = $exePath; Publisher = $pubInfo.Publisher; Signed = $pubInfo.Signed }
            $svcLabel = Get-ServiceLabelForPid $newId
            $cmdLine = if ($cim -and $cim.CommandLine) {
                Expand-DecodedCommandLine $cim.CommandLine
            } elseif ($exePath) {
                $exePath
            } elseif ($svcLabel) {
                "Protected Windows Service Host ($svcLabel)"
            } else {
                "Protected system process (Run as Admin for command line)"
            }

            $friendlyDesc = Get-ProcessFriendlyDescription -ProcName $pName -IsHidden (-not $hasWindow) -ServiceDesc $svcLabel
            $parentChain = "$parentName (PID $parentPid) -> $pName.exe (PID $newId)"
            $isScriptHost = ($pName -in @("powershell", "pwsh", "cmd", "wscript", "cscript", "mshta", "rundll32", "schtasks", "bitsadmin"))

            if ($hasWindow) {
                if ($Settings.LogAppsAndWindows) {
                    Emit-ActivityEvent -Category "APP" -Badge "APP OPENED" `
                        -Title "$pName.exe opened ('$($pInfo.Title)')" `
                        -Subtitle "$friendlyDesc - launched by $parentName" `
                        -Details "Publisher: $($pubInfo.Publisher) | PID: $newId | Parent: $parentName" `
                        -Severity "Success" `
                        -ProcessId $newId -ProcessName "$pName.exe" -ProcessPath $exePath `
                        -ParentChain $parentChain -CommandLine $cmdLine `
                        -Publisher $pubInfo.Publisher -IsSigned $pubInfo.Signed
                }
            } elseif ($Settings.DeepBackgroundMode -and $Settings.LogHiddenProcesses) {
                $badge = if ($isScriptHost) { "SILENT SCRIPT" } else { "HIDDEN SPAWN" }
                $sev   = if ($isScriptHost -or -not $pubInfo.Signed) { "Warning" } else { "Hidden" }
                $svcTag = if ($svcLabel) { " [$svcLabel]" } else { "" }
                Emit-ActivityEvent -Category "HIDDEN" -Badge $badge `
                    -Title "Background process $pName.exe$svcTag started silently by $parentName" `
                    -Subtitle "$friendlyDesc (no window shown)" `
                    -Details "Publisher: $($pubInfo.Publisher) | PID: $newId | Parent: $parentName (PID $parentPid)" `
                    -Severity $sev `
                    -ProcessId $newId -ProcessName "$pName.exe" -ProcessPath $exePath `
                    -ParentChain $parentChain -CommandLine $cmdLine `
                    -Publisher $pubInfo.Publisher -IsSigned $pubInfo.Signed
            }
        }
    }

    foreach ($oldId in $Procs.Keys) {
        if (-not $CurrentProcs.ContainsKey($oldId)) {
            $oldProc = $Procs[$oldId]
            if ($Settings.ExcludedProcesses -contains $oldProc.Name) { continue }
            $exitKey = "$oldId-$($oldProc.Name)"
            $exitMeta = if ($script:PidMetaCache.ContainsKey($exitKey)) { $script:PidMetaCache[$exitKey] } else { Get-PublisherInfo -ExePath "" -FallbackName $oldProc.Name }
            $wasVisible = ($oldProc.Handle -ne 0 -and -not [string]::IsNullOrWhiteSpace($oldProc.Title))
            if ($wasVisible) {
                if ($Settings.LogAppsAndWindows) {
                    Emit-ActivityEvent -Category "APP" -Badge "APP CLOSED" `
                        -Title "$($oldProc.Name).exe closed" `
                        -Subtitle "Application exited (window: '$($oldProc.Title)')" `
                        -Details "PID: $oldId" `
                        -Severity "Info" `
                        -ProcessId $oldId -ProcessName "$($oldProc.Name).exe" -ProcessPath $(if ($exitMeta.Path) { $exitMeta.Path } else { "" }) `
                        -Publisher $exitMeta.Publisher -IsSigned $exitMeta.Signed
                }
            } elseif ($Settings.DeepBackgroundMode -and $Settings.LogHiddenProcesses -and $oldProc.Name -notin @("conhost", "backgroundTaskHost")) {
                Emit-ActivityEvent -Category "HIDDEN" -Badge "BG EXIT" `
                    -Title "Background process $($oldProc.Name).exe exited" `
                    -Subtitle (Get-ProcessFriendlyDescription -ProcName $oldProc.Name -IsHidden $true -ServiceDesc "") `
                    -Details "PID: $oldId" `
                    -Severity "Info" `
                    -ProcessId $oldId -ProcessName "$($oldProc.Name).exe" -ProcessPath $(if ($exitMeta.Path) { $exitMeta.Path } else { "" }) `
                    -Publisher $exitMeta.Publisher -IsSigned $exitMeta.Signed
            }
        }
    }
    $Procs = $CurrentProcs

    # --- B. DNS Cache Lookups & Telemetry Domains ---
    if ($Settings.LogDnsLookups) {
        foreach ($d in (Get-DnsClientCache)) {
            if ($d.Data -and $d.Entry) { $script:IpToDomainMap[$d.Data] = $d.Entry }
            if ($d.Entry -and -not $DnsSeen.ContainsKey($d.Entry)) {
                $DnsSeen[$d.Entry] = $true
                if ($d.Entry -notin @("localhost", "wpad")) {
                    $isTelemetry = ($d.Entry -match "telemetry|vortex|settings-win|data\.microsoft|events\.data|aria|metrics|analytics|crashlytics|diag")
                    $badge = if ($isTelemetry) { "BG TELEMETRY" } else { "DNS LOOKUP" }
                    $sub = if ($isTelemetry) {
                        "Background diagnostic or telemetry domain resolved silently"
                    } else {
                        "Domain resolved$(if ($d.Data) { " to $($d.Data)" })"
                    }
                    Emit-ActivityEvent -Category "DNS" -Badge $badge `
                        -Title "Resolved domain: $($d.Entry)" `
                        -Subtitle $sub `
                        -Details "Record: $($d.Data) | TTL: $($d.TimeToLive)s" `
                        -Severity $(if ($isTelemetry) { "Warning" } else { "Accent" }) `
                        -RemoteIp $d.Data -ResolvedHost $d.Entry
                }
            }
        }
    }

    # --- C. Fast Network Connections & Open Listening Ports ---
    $NetSnap = Get-FastNetSnapshot
    if ($Settings.LogNetworkConnections) {
        foreach ($c in $NetSnap.Established) {
            if ($c.Pid -eq $SelfPid -or $c.Pid -eq $ParentSelfPid) { continue }
            if ($c.RemoteAddress -notmatch "^(127\.|0\.|::1|fe80:|10\.|192\.168\.|172\.(1[6-9]|2[0-9]|3[0-1])\.|fc00:|fd00:)") {
                $Key = "$($c.Pid)-$($c.RemoteEndpoint)"
                if (-not $NetSeen.ContainsKey($Key)) {
                    $NetSeen[$Key] = $true
                    $procInfo = $CurrentProcs[$c.Pid]
                    $appName = if ($procInfo) { $procInfo.Name } else { (Get-Process -Id $c.Pid).ProcessName }
                    if (-not $appName) { $appName = "System" }
                    if ($Settings.ExcludedProcesses -contains $appName) { continue }

                    $isHiddenApp = ($null -eq $procInfo -or $procInfo.Handle -eq 0 -or [string]::IsNullOrWhiteSpace($procInfo.Title))
                    $svcLabel = Get-ServiceLabelForPid $c.Pid
                    $svcNote = if ($svcLabel) { " [$svcLabel]" } else { "" }
                    $portDesc = Get-PortMeaning $c.RemotePort
                    $knownHost = if ($script:IpToDomainMap.ContainsKey($c.RemoteAddress)) { $script:IpToDomainMap[$c.RemoteAddress] } else { "" }

                    $visibilityNote = if ($isHiddenApp) { "Windowless background process" } else { "Active desktop app" }
                    $netMeta = Get-ProcessPathAndTrust $c.Pid $appName
                    $netChain = if ($svcLabel) { "Windows Service -> $appName.exe [$svcLabel] (PID $($c.Pid))" } else { "$appName.exe (PID $($c.Pid))" }
                    Emit-ActivityEvent -Category "NETWORK" -Badge $(if ($isHiddenApp) { "BG NETWORK" } else { "INTERNET" }) `
                        -Title "$appName.exe$svcNote connected to $($c.RemoteEndpoint)" `
                        -Subtitle "$visibilityNote via $portDesc" `
                        -Details "PID: $($c.Pid) | Local: $($c.LocalEndpoint) -> Remote: $($c.RemoteEndpoint) ($($c.State))" `
                        -Severity $(if ($isHiddenApp) { "Hidden" } else { "Info" }) `
                        -ProcessId $c.Pid -ProcessName "$appName.exe" -ProcessPath $netMeta.Path `
                        -ParentChain $netChain -Publisher $netMeta.Publisher -IsSigned $netMeta.Signed `
                        -RemoteIp $c.RemoteAddress -RemotePort $c.RemotePort -ResolvedHost $knownHost
                }
            }
        }
    }

    if ($Settings.DeepBackgroundMode -and $Settings.LogListeningPorts) {
        foreach ($l in $NetSnap.Listening) {
            if ($l.Pid -eq $SelfPid -or $l.Pid -eq $ParentSelfPid) { continue }
            $LKey = "$($l.Pid)-$($l.LocalEndpoint)"
            if (-not $ListenSeen.ContainsKey($LKey)) {
                $ListenSeen[$LKey] = $true
                $procInfo = $CurrentProcs[$l.Pid]
                $appName = if ($procInfo) { $procInfo.Name } else { (Get-Process -Id $l.Pid).ProcessName }
                if (-not $appName) { $appName = "System" }
                if ($Settings.ExcludedProcesses -contains $appName) { continue }

                $portMeta = Get-ProcessPathAndTrust $l.Pid $appName
                $pSvcLabel = Get-ServiceLabelForPid $l.Pid
                $portChain = if ($pSvcLabel) { "Windows Service -> $appName.exe [$pSvcLabel] (PID $($l.Pid))" } else { "$appName.exe (PID $($l.Pid))" }
                Emit-ActivityEvent -Category "NETWORK" -Badge "PORT OPENED" `
                    -Title "$appName.exe opened listening port $($l.LocalPort) on $($l.LocalAddress)" `
                    -Subtitle "Process started listening for incoming connections ($(Get-PortMeaning $l.LocalPort))" `
                    -Details "PID: $($l.Pid) | Bind: $($l.LocalEndpoint)" `
                    -Severity "Warning" `
                    -ProcessId $l.Pid -ProcessName "$appName.exe" -ProcessPath $portMeta.Path `
                    -ParentChain $portChain -Publisher $portMeta.Publisher -IsSigned $portMeta.Signed -RemotePort $l.LocalPort
            }
        }
    }

    # --- D. Hardware Privacy Monitor (Mic / Webcam / Location) every 2 cycles (~1.8s) ---
    $PrivacyNow = $null
    if ($LoopCounter % 2 -eq 0 -or $ForceSnapshot) {
        if ($Settings.LogHardwarePrivacy) {
            $PrivacyNow = Get-HardwarePrivacyEntries -EmitChanges
        } else {
            $PrivacyNow = Get-HardwarePrivacyEntries
        }
    }

    # --- E. Windows Service Transitions every 3 cycles ---
    if ($Settings.LogWindowsServices -and ($LoopCounter % 3 -eq 0 -or $ForceSnapshot)) {
        $svcChanged = $false
        foreach ($s in (Get-Service)) {
            $statusStr = [string]$s.Status
            if ($Services.ContainsKey($s.Name) -and $Services[$s.Name].Status -ne $statusStr) {
                $oldStatus = $Services[$s.Name].Status
                $Services[$s.Name].Status = $statusStr
                $svcChanged = $true
                Emit-ActivityEvent -Category "SERVICE" -Badge "WINDOWS SVC" `
                    -Title "Service '$($s.DisplayName)' changed from $oldStatus to $statusStr" `
                    -Subtitle "Background Windows Service ($($s.Name)) transitioned state" `
                    -Details "Service: $($s.Name) | State: $oldStatus -> $statusStr" `
                    -Severity "Accent"
            }
        }
        if ($svcChanged) { Refresh-ServicePidMap }
    }

    # --- F. Persistence & Dropped Executables every 4 cycles (~3.6s) ---
    if ($Settings.DeepBackgroundMode -and ($LoopCounter % 4 -eq 0 -or $ForceSnapshot)) {
        if ($Settings.LogFileDrops) {
            foreach ($dir in $WatchDirs) {
                foreach ($f in (Get-ChildItem -Path $dir -File -ErrorAction SilentlyContinue)) {
                    if (-not $SeenFiles.ContainsKey($f.FullName)) {
                        $SeenFiles[$f.FullName] = $true
                        if ($f.Extension -match "^\.(exe|dll|ps1|bat|cmd|msi|vbs|scr|tmp)$") {
                            $sizeKb = [math]::Round($f.Length / 1KB, 1)
                            [void]$script:SessionFileDrops.Add(@{
                                name = $f.Name; path = $f.FullName; sizeKb = $sizeKb; time = (Get-Date -Format 'HH:mm:ss')
                            })
                            $dropPub = Get-PublisherInfo -ExePath $f.FullName
                            Emit-ActivityEvent -Category "SECURITY" -Badge "FILE DROPPED" `
                                -Title "New $($f.Extension) file created in $(Split-Path $dir -Leaf): $($f.Name)" `
                                -Subtitle "A background process or download wrote an executable/script file ($sizeKb KB)" `
                                -Details "Path: $($f.FullName) | Size: $sizeKb KB" `
                                -Severity "Warning" `
                                -ProcessPath $f.FullName -Publisher $dropPub.Publisher -IsSigned $dropPub.Signed
                        }
                    }
                }
            }
        }

        if ($Settings.LogStartupChanges) {
            foreach ($rk in @("HKCU:\Software\Microsoft\Windows\CurrentVersion\Run", "HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce")) {
                if (Test-Path $rk) {
                    $Props = Get-ItemProperty -Path $rk
                    foreach ($p in $Props.PSObject.Properties) {
                        if ($p.Name -notlike "PS*") {
                            $sKey = "$rk|$($p.Name)"
                            $val = [string]$p.Value
                            if (-not $StartupSnapshot.ContainsKey($sKey)) {
                                $StartupSnapshot[$sKey] = $val
                                Emit-ActivityEvent -Category "SECURITY" -Badge "STARTUP MOD" `
                                    -Title "New Windows Startup entry added: '$($p.Name)'" `
                                    -Subtitle "A program registered itself to auto-start at Windows sign-in" `
                                    -Details "Registry: $rk\$($p.Name) = $val" `
                                    -Severity "Warning" `
                                    -CommandLine $val
                            }
                        }
                    }
                }
            }
        }
    }

    # --- G. Scheduled Tasks Check & Full Snapshot Refresh every 8 cycles (~7.2s) or on demand ---
    if ($ForceSnapshot -or ($LoopCounter % 8 -eq 0)) {
        if ($Settings.DeepBackgroundMode -and $Settings.LogScheduledTasks) {
            $AllTasks = @(Get-ScheduledTask)
            foreach ($t in $AllTasks) {
                $tKey = "$($t.TaskPath)$($t.TaskName)"
                $tState = [string]$t.State
                if ($Tasks.ContainsKey($tKey) -and $Tasks[$tKey] -ne $tState) {
                    $oldState = $Tasks[$tKey]
                    $Tasks[$tKey] = $tState
                    $taskPub = if ($t.Author) { $t.Author } else { "Windows Scheduler" }
                    if ($tState -eq "Running") {
                        Emit-ActivityEvent -Category "TASK" -Badge "SCHED TASK" `
                            -Title "Scheduled Task '$($t.TaskName)' started silently in background" `
                            -Subtitle "Triggered automatically by Windows Task Scheduler ($($t.TaskPath))" `
                            -Details "Task: $tKey | Author: $($t.Author) | $($t.Description)" `
                            -Severity "Hidden" -Publisher $taskPub -IsSigned $true
                    } else {
                        Emit-ActivityEvent -Category "TASK" -Badge "TASK DONE" `
                            -Title "Scheduled Task '$($t.TaskName)' finished ($tState)" `
                            -Subtitle "Background scheduled task completed" `
                            -Details "Task: $tKey | State: $oldState -> $tState" `
                            -Severity "Info" -Publisher $taskPub -IsSigned $true
                    }
                }
            }
        }
        if ($null -eq $PrivacyNow) { $PrivacyNow = Get-HardwarePrivacyEntries }
        Emit-FullSystemSnapshot -ProcSnapshot $Procs -NetSnap $NetSnap -PrivacyEntries $PrivacyNow -AllTasks $AllTasks
    }

    # --- H. Battery Percentage & Power State Monitor ---
    if ($Settings.LogBatteryStatus -and ($LoopCounter -eq 1 -or $LoopCounter % 5 -eq 0 -or $ForceSnapshot)) {
        try {
            $bat = Get-CimInstance Win32_Battery -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($null -ne $bat) {
                $pct = [int]$bat.EstimatedChargeRemaining
                $statusCode = [int]$bat.BatteryStatus
                $isPlugged = ($statusCode -in @(2, 6, 7, 8, 9))
                $stateText = if ($statusCode -eq 2) { "Plugged In (AC)" }
                             elseif ($statusCode -in @(6, 7, 8, 9)) { "Charging" }
                             elseif ($statusCode -eq 1) { "On Battery (Discharging)" }
                             else { "Battery Status $statusCode" }
                $runMin = if ($bat.EstimatedRunTime -and $bat.EstimatedRunTime -lt 100000) { "$($bat.EstimatedRunTime) min remaining" } else { "Calculating / AC Power" }

                $nowUtc = [DateTime]::UtcNow
                $shouldEmitBat = $false
                $batReason = "Scheduled battery check"
                if ($null -eq $script:LastBatteryEmitUtc) {
                    $shouldEmitBat = $true
                    $batReason = "Initial battery status"
                } elseif ($script:LastBatteryPlugged -ne $isPlugged) {
                    $shouldEmitBat = $true
                    $batReason = if ($isPlugged) { "Power adapter connected" } else { "Power adapter disconnected" }
                } elseif (($nowUtc - $script:LastBatteryEmitUtc).TotalMinutes -ge [Math]::Max(1, $Settings.BatteryIntervalMinutes)) {
                    $shouldEmitBat = $true
                    $batReason = "Periodic battery check (every $($Settings.BatteryIntervalMinutes) min)"
                } elseif ($pct -le 20 -and $script:LastBatteryPct -gt 20) {
                    $shouldEmitBat = $true
                    $batReason = "Low battery threshold reached"
                }

                if ($shouldEmitBat) {
                    $script:LastBatteryEmitUtc = $nowUtc
                    $script:LastBatteryPct = $pct
                    $script:LastBatteryPlugged = $isPlugged
                    $batSev = if ($pct -le 15 -and -not $isPlugged) { "Warning" } else { "Info" }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "BATTERY" `
                        -Title "Battery at $pct% ($stateText)" `
                        -Subtitle "$batReason - $runMin" `
                        -Details "Charge: $pct% | State: $stateText | Interval: $($Settings.BatteryIntervalMinutes) min" `
                        -Severity $batSev -Publisher "Windows Power Manager" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- I. Windows Notification Popup Monitor (detects toast popups & likely source app) ---
    if ($Settings.LogNotifications -and ($LoopCounter % 2 -eq 0 -or $ForceSnapshot)) {
        try {
            $wpnDir = Join-Path $env:LOCALAPPDATA "Microsoft\Windows\Notifications"
            $wpnWal = Join-Path $wpnDir "wpndatabase.db-wal"
            $wpnDb  = Join-Path $wpnDir "wpndatabase.db"
            $targetFile = if (Test-Path $wpnWal) { $wpnWal } elseif (Test-Path $wpnDb) { $wpnDb } else { $null }
            if ($targetFile) {
                $fi = Get-Item $targetFile -ErrorAction SilentlyContinue
                if ($fi) {
                    if ($null -eq $script:LastWpnWriteUtc) {
                        $script:LastWpnWriteUtc = $fi.LastWriteTimeUtc
                    } elseif ($fi.LastWriteTimeUtc -gt $script:LastWpnWriteUtc) {
                        $script:LastWpnWriteUtc = $fi.LastWriteTimeUtc
                        $causeApp = "Windows Notification Service"
                        $causePath = ""
                        try {
                            # Inspect tail bytes of WAL/DB for recent app identifier (AUMID / .exe)
                            $fs = [System.IO.File]::Open($targetFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                            try {
                                $len = [int][Math]::Min(32768, $fs.Length)
                                if ($len -gt 0) {
                                    $fs.Seek(-$len, [System.IO.SeekOrigin]::End) | Out-Null
                                    $buf = New-Object byte[] $len
                                    $read = $fs.Read($buf, 0, $len)
                                    $ascii = [System.Text.Encoding]::ASCII.GetString($buf, 0, $read)
                                    $matches = [regex]::Matches($ascii, '(?i)([A-Za-z0-9_\.-]{3,40}\.exe|Microsoft\.[A-Za-z0-9\.]{3,35}|Discord|Slack|Teams|Chrome|Edge|Firefox|WhatsApp|Telegram|Spotify|Steam|Outlook)')
                                    if ($matches.Count -gt 0) {
                                        $candidate = $matches[$matches.Count - 1].Value
                                        if ($candidate -notmatch '(?i)AngelSystemLoggerPro|wpn') {
                                            $causeApp = $candidate
                                        }
                                    }
                                }
                            } finally {
                                $fs.Close()
                            }
                        } catch { }

                        if ($causeApp -notmatch '(?i)AngelSystemLoggerPro') {
                            Emit-ActivityEvent -Category "SYSTEM" -Badge "NOTIFICATION" `
                                -Title "Windows notification popup triggered by $causeApp" `
                                -Subtitle "Windows Push Notification database updated when a toast/alert appeared" `
                                -Details "Source: $causeApp | Store: $(Split-Path $targetFile -Leaf)" `
                                -Severity "Info" -ProcessName $causeApp -ProcessPath $causePath `
                                -Publisher "Windows Notification Platform" -IsSigned $true
                        }
                    }
                }
            }
        } catch { }
    }

    # --- J. USB & Removable Hardware Devices (every 5 cycles) ---
    if ($Settings.LogUsbDevices -and ($LoopCounter % 5 -eq 0 -or $ForceSnapshot)) {
        try {
            $curUsb = @{}
            foreach ($dev in (Get-CimInstance Win32_PnPEntity -Filter "PNPClass = 'USB' OR PNPClass = 'DiskDrive' OR PNPClass = 'WPD'" -ErrorAction SilentlyContinue)) {
                if ($dev.DeviceID -and $dev.Name) {
                    $curUsb[$dev.DeviceID] = $dev.Name
                }
            }
            if ($null -eq $script:SeenUsbDevices) {
                $script:SeenUsbDevices = $curUsb
            } else {
                foreach ($id in $curUsb.Keys) {
                    if (-not $script:SeenUsbDevices.ContainsKey($id)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "USB CONNECTED" `
                            -Title "Hardware / USB device connected: $($curUsb[$id])" `
                            -Subtitle "Windows Plug-and-Play detected a newly attached USB or storage device" `
                            -Details "DeviceID: $id" `
                            -Severity "Info" -Publisher "Windows Plug and Play" -IsSigned $true
                    }
                }
                foreach ($oldId in $script:SeenUsbDevices.Keys) {
                    if (-not $curUsb.ContainsKey($oldId)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "USB REMOVED" `
                            -Title "Hardware / USB device disconnected: $($script:SeenUsbDevices[$oldId])" `
                            -Subtitle "USB or storage device was removed from the computer" `
                            -Details "DeviceID: $oldId" `
                            -Severity "Info" -Publisher "Windows Plug and Play" -IsSigned $true
                    }
                }
                $script:SeenUsbDevices = $curUsb
            }
        } catch { }
    }

    # --- K. Audio & Bluetooth Device Changes (every 6 cycles) ---
    if ($Settings.LogAudioBluetooth -and ($LoopCounter % 6 -eq 0 -or $ForceSnapshot)) {
        try {
            $curAv = @{}
            foreach ($dev in (Get-CimInstance Win32_PnPEntity -Filter "PNPClass = 'AudioEndpoint' OR PNPClass = 'Bluetooth' OR PNPClass = 'MEDIA'" -ErrorAction SilentlyContinue)) {
                if ($dev.DeviceID -and $dev.Name) {
                    $curAv[$dev.DeviceID] = "$($dev.PNPClass): $($dev.Name)"
                }
            }
            if ($null -eq $script:SeenAvDevices) {
                $script:SeenAvDevices = $curAv
            } else {
                foreach ($id in $curAv.Keys) {
                    if (-not $script:SeenAvDevices.ContainsKey($id)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "AUDIO / BT" `
                            -Title "Audio/Bluetooth device added: $($curAv[$id])" `
                            -Subtitle "Windows detected a new audio endpoint or Bluetooth device" `
                            -Details "DeviceID: $id" `
                            -Severity "Info" -Publisher "Windows Audio/Bluetooth" -IsSigned $true
                    }
                }
                foreach ($oldId in $script:SeenAvDevices.Keys) {
                    if (-not $curAv.ContainsKey($oldId)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "AUDIO / BT" `
                            -Title "Audio/Bluetooth device removed: $($script:SeenAvDevices[$oldId])" `
                            -Subtitle "Audio endpoint or Bluetooth device disconnected" `
                            -Details "DeviceID: $oldId" `
                            -Severity "Info" -Publisher "Windows Audio/Bluetooth" -IsSigned $true
                    }
                }
                $script:SeenAvDevices = $curAv
            }
        } catch { }
    }

    # --- L. Wi-Fi / Ethernet Network Adapter & SSID Changes (every 5 cycles) ---
    if ($Settings.LogWifiNetwork -and ($LoopCounter % 5 -eq 0 -or $ForceSnapshot)) {
        try {
            $curAdapters = @{}
            foreach ($nic in (Get-CimInstance Win32_NetworkAdapter -Filter "PhysicalAdapter = True" -ErrorAction SilentlyContinue)) {
                if ($nic.Name) {
                    $curAdapters[$nic.Name] = [string]$nic.NetConnectionStatus
                }
            }
            if ($null -eq $script:SeenAdapters) {
                $script:SeenAdapters = $curAdapters
            } else {
                foreach ($n in $curAdapters.Keys) {
                    if ($script:SeenAdapters.ContainsKey($n) -and $script:SeenAdapters[$n] -ne $curAdapters[$n]) {
                        $st = if ($curAdapters[$n] -eq "2") { "Connected" } elseif ($curAdapters[$n] -eq "7") { "Disconnected" } else { "State $($curAdapters[$n])" }
                        Emit-ActivityEvent -Category "NETWORK" -Badge "NET ADAPTER" `
                            -Title "Network adapter '$n' changed to $st" `
                            -Subtitle "Wi-Fi, Ethernet, or VPN interface link status changed" `
                            -Details "Adapter: $n | Status Code: $($curAdapters[$n])" `
                            -Severity "Info" -Publisher "Windows Networking" -IsSigned $true
                    }
                }
                $script:SeenAdapters = $curAdapters
            }
        } catch { }
    }

    # --- M. Clipboard Activity Metadata (Privacy-Safe: logs copy event & type only, never content) ---
    if ($Settings.LogClipboardActivity -and ($LoopCounter % 2 -eq 0)) {
        try {
            if (-not $script:ClipApiLoaded) {
                Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class AngelClipProbe {
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] public static extern IntPtr GetClipboardOwner();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint format);
}
"@ -ErrorAction SilentlyContinue
                $script:ClipApiLoaded = $true
            }
            $seq = [AngelClipProbe]::GetClipboardSequenceNumber()
            if ($null -eq $script:LastClipSeq) {
                $script:LastClipSeq = $seq
            } elseif ($seq -ne $script:LastClipSeq -and $seq -gt 0) {
                $script:LastClipSeq = $seq
                $ownerHwnd = [AngelClipProbe]::GetClipboardOwner()
                $ownerPid = [uint32]0
                if ($ownerHwnd -ne [IntPtr]::Zero) {
                    [void][AngelClipProbe]::GetWindowThreadProcessId($ownerHwnd, [ref]$ownerPid)
                }
                $ownerName = "Windows App"
                if ($ownerPid -gt 0 -and $CurrentProcs.ContainsKey([int]$ownerPid)) {
                    $ownerName = "$($CurrentProcs[[int]$ownerPid].Name).exe"
                }
                $clipKind = if ([AngelClipProbe]::IsClipboardFormatAvailable(15)) { "Files" }
                            elseif ([AngelClipProbe]::IsClipboardFormatAvailable(2)) { "Image" }
                            elseif ([AngelClipProbe]::IsClipboardFormatAvailable(13)) { "Text" }
                            else { "Data" }
                Emit-ActivityEvent -Category "PRIVACY" -Badge "CLIPBOARD" `
                    -Title "$ownerName copied $clipKind to the Windows Clipboard" `
                    -Subtitle "Privacy-safe clipboard metadata logged (actual copied content is never read or stored)" `
                    -Details "Format: $clipKind | Seq: $seq | Owner PID: $ownerPid" `
                    -Severity "Info" -ProcessId ([int]$ownerPid) -ProcessName $ownerName `
                    -Publisher "Windows Clipboard" -IsSigned $true
            }
        } catch { }
    }

    # --- N. Desktop & Documents User File Activity (every 5 cycles) ---
    if ($Settings.LogUserFileActivity -and ($LoopCounter % 5 -eq 0 -or $ForceSnapshot)) {
        try {
            $userDirs = @(
                [Environment]::GetFolderPath('Desktop'),
                [Environment]::GetFolderPath('MyDocuments')
            ) | Where-Object { $_ -and (Test-Path $_) }
            if ($null -eq $script:SeenUserFiles) {
                $script:SeenUserFiles = @{}
                foreach ($ud in $userDirs) {
                    foreach ($f in (Get-ChildItem -Path $ud -File -ErrorAction SilentlyContinue)) {
                        $script:SeenUserFiles[$f.FullName] = $f.LastWriteTimeUtc
                    }
                }
            } else {
                foreach ($ud in $userDirs) {
                    $folderLeaf = Split-Path $ud -Leaf
                    foreach ($f in (Get-ChildItem -Path $ud -File -ErrorAction SilentlyContinue)) {
                        if ($f.Name -eq "desktop.ini") { continue }
                        if (-not $script:SeenUserFiles.ContainsKey($f.FullName)) {
                            $script:SeenUserFiles[$f.FullName] = $f.LastWriteTimeUtc
                            $kb = [math]::Round($f.Length / 1KB, 1)
                            Emit-ActivityEvent -Category "SYSTEM" -Badge "FILE CREATED" `
                                -Title "New file created in ${folderLeaf}: $($f.Name)" `
                                -Subtitle "User or application saved a new file ($kb KB)" `
                                -Details "Path: $($f.FullName) | Size: $kb KB" `
                                -Severity "Info" -ProcessPath $f.FullName -Publisher "Windows File System" -IsSigned $true
                        } elseif ($script:SeenUserFiles[$f.FullName] -ne $f.LastWriteTimeUtc) {
                            $script:SeenUserFiles[$f.FullName] = $f.LastWriteTimeUtc
                            $kb = [math]::Round($f.Length / 1KB, 1)
                            Emit-ActivityEvent -Category "SYSTEM" -Badge "FILE SAVED" `
                                -Title "File modified in ${folderLeaf}: $($f.Name)" `
                                -Subtitle "Existing document or file was updated ($kb KB)" `
                                -Details "Path: $($f.FullName) | Size: $kb KB" `
                                -Severity "Info" -ProcessPath $f.FullName -Publisher "Windows File System" -IsSigned $true
                        }
                    }
                }
            }
        } catch { }
    }

    # --- O. Software Installs & Uninstalls (every 12 cycles) ---
    if ($Settings.LogInstalledApps -and ($LoopCounter % 12 -eq 0 -or $ForceSnapshot)) {
        try {
            $curApps = @{}
            $uninstKeys = @(
                "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*",
                "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*",
                "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*"
            )
            foreach ($uk in $uninstKeys) {
                foreach ($item in (Get-ItemProperty $uk -ErrorAction SilentlyContinue)) {
                    if ($item.DisplayName) {
                        $curApps[$item.DisplayName] = if ($item.DisplayVersion) { [string]$item.DisplayVersion } else { "" }
                    }
                }
            }
            if ($null -eq $script:SeenInstalledApps) {
                $script:SeenInstalledApps = $curApps
            } else {
                foreach ($app in $curApps.Keys) {
                    if (-not $script:SeenInstalledApps.ContainsKey($app)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "APP INSTALLED" `
                            -Title "New software installed: $app $($curApps[$app])" `
                            -Subtitle "A new application registered itself in Windows Installed Apps" `
                            -Details "Name: $app | Version: $($curApps[$app])" `
                            -Severity "Success" -Publisher "Windows Installer" -IsSigned $true
                    }
                }
                foreach ($oldApp in $script:SeenInstalledApps.Keys) {
                    if (-not $curApps.ContainsKey($oldApp)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "APP REMOVED" `
                            -Title "Software uninstalled: $oldApp" `
                            -Subtitle "Application was removed from Windows Installed Apps" `
                            -Details "Name: $oldApp" `
                            -Severity "Info" -Publisher "Windows Installer" -IsSigned $true
                    }
                }
                $script:SeenInstalledApps = $curApps
            }
        } catch { }
    }

    # --- P. Windows Event Log Alerts (Crashes, System Errors, Windows Updates every 10 cycles) ---
    if ($Settings.LogWindowsUpdates -and ($LoopCounter % 10 -eq 0 -or $ForceSnapshot)) {
        try {
            if ($null -eq $script:LastWinEventTime) {
                $script:LastWinEventTime = (Get-Date).AddSeconds(-2)
            } else {
                $since = $script:LastWinEventTime
                $script:LastWinEventTime = Get-Date
                $evts = Get-WinEvent -FilterHashtable @{ LogName = @('Application','System'); Level = @(1,2,3); StartTime = $since } -MaxEvents 6 -ErrorAction SilentlyContinue
                foreach ($we in $evts) {
                    $msg = if ($we.Message) { ($we.Message -replace '\s+',' ').Trim() } else { "Windows Event ID $($we.Id)" }
                    if ($msg.Length -gt 160) { $msg = $msg.Substring(0, 157) + "..." }
                    $sevLabel = if ($we.Level -le 2) { "Warning" } else { "Info" }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "WIN EVENT" `
                        -Title "$($we.ProviderName) (Event $($we.Id))" `
                        -Subtitle $msg `
                        -Details "Log: $($we.LogName) | Level: $($we.LevelDisplayName)" `
                        -Severity $sevLabel -Publisher $we.ProviderName -IsSigned $true
                }
            }
        } catch { }
    }

    # --- Q. Display / Monitor & Resolution Changes (every 6 cycles) ---
    if ($Settings.LogDisplaySession -and ($LoopCounter % 6 -eq 0 -or $ForceSnapshot)) {
        try {
            $curDisplays = @()
            foreach ($vc in (Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue)) {
                if ($vc.CurrentHorizontalResolution -and $vc.CurrentVerticalResolution) {
                    $curDisplays += "$($vc.Name): $($vc.CurrentHorizontalResolution)x$($vc.CurrentVerticalResolution)"
                }
            }
            $dispSig = ($curDisplays | Sort-Object) -join " | "
            if ($null -eq $script:LastDisplaySig) {
                $script:LastDisplaySig = $dispSig
            } elseif ($dispSig -and $dispSig -ne $script:LastDisplaySig) {
                $script:LastDisplaySig = $dispSig
                Emit-ActivityEvent -Category "SYSTEM" -Badge "DISPLAY" `
                    -Title "Display / monitor configuration changed" `
                    -Subtitle $dispSig `
                    -Details "Active Displays: $dispSig" `
                    -Severity "Info" -Publisher "Windows Display Manager" -IsSigned $true
            }
        } catch { }
    }

    # --- R. Windows Firewall Profile State Changes (every 12 cycles) ---
    if ($Settings.LogFirewallChanges -and ($LoopCounter % 12 -eq 0 -or $ForceSnapshot)) {
        try {
            $curFw = @{}
            foreach ($fp in (Get-NetFirewallProfile -ErrorAction SilentlyContinue)) {
                $curFw[$fp.Name] = [bool]$fp.Enabled
            }
            if ($null -eq $script:SeenFirewall) {
                $script:SeenFirewall = $curFw
            } else {
                foreach ($fn in $curFw.Keys) {
                    if ($script:SeenFirewall.ContainsKey($fn) -and $script:SeenFirewall[$fn] -ne $curFw[$fn]) {
                        $st = if ($curFw[$fn]) { "ENABLED" } else { "DISABLED" }
                        Emit-ActivityEvent -Category "SECURITY" -Badge "FIREWALL" `
                            -Title "Windows Firewall profile '$fn' was $st" `
                            -Subtitle "Network firewall protection state changed on this computer" `
                            -Details "Profile: $fn | Enabled: $($curFw[$fn])" `
                            -Severity $(if ($curFw[$fn]) { "Success" } else { "Warning" }) `
                            -Publisher "Windows Defender Firewall" -IsSigned $true
                    }
                }
                $script:SeenFirewall = $curFw
            }
        } catch { }
    }

    # --- S. Windows Defender / Antivirus Protection Changes (every 15 cycles) ---
    if ($Settings.LogDefenderStatus -and ($LoopCounter % 15 -eq 0 -or $ForceSnapshot)) {
        try {
            $mp = Get-MpComputerStatus -ErrorAction SilentlyContinue
            if ($null -ne $mp) {
                $rt = [bool]$mp.RealTimeProtectionEnabled
                if ($null -eq $script:LastDefenderRt) {
                    $script:LastDefenderRt = $rt
                } elseif ($script:LastDefenderRt -ne $rt) {
                    $script:LastDefenderRt = $rt
                    $st = if ($rt) { "ENABLED" } else { "DISABLED" }
                    Emit-ActivityEvent -Category "SECURITY" -Badge "DEFENDER" `
                        -Title "Windows Defender Real-Time Protection was $st" `
                        -Subtitle "Antivirus real-time scanning status changed" `
                        -Details "RealTimeProtectionEnabled: $rt | Engine: $($mp.AMEngineVersion)" `
                        -Severity $(if ($rt) { "Success" } else { "Warning" }) `
                        -Publisher "Microsoft Defender" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- T. System Sleep, Wake & Power Transitions (every 10 cycles) ---
    if ($Settings.LogPowerSleepWake -and ($LoopCounter % 10 -eq 0 -or $ForceSnapshot)) {
        try {
            if ($null -eq $script:LastPowerEventTime) {
                $script:LastPowerEventTime = (Get-Date).AddSeconds(-2)
            } else {
                $sincePwr = $script:LastPowerEventTime
                $script:LastPowerEventTime = Get-Date
                $pEvts = Get-WinEvent -FilterHashtable @{ LogName = 'System'; ProviderName = @('Microsoft-Windows-Power-Troubleshooter','Microsoft-Windows-Kernel-Power'); StartTime = $sincePwr } -MaxEvents 4 -ErrorAction SilentlyContinue
                foreach ($pe in $pEvts) {
                    $pMsg = if ($pe.Message) { ($pe.Message -replace '\s+',' ').Trim() } else { "Power transition Event $($pe.Id)" }
                    if ($pMsg.Length -gt 150) { $pMsg = $pMsg.Substring(0, 147) + "..." }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "POWER / WAKE" `
                        -Title "System power / sleep / wake event ($($pe.ProviderName))" `
                        -Subtitle $pMsg `
                        -Details "Event ID: $($pe.Id) | Time: $($pe.TimeCreated)" `
                        -Severity "Info" -Publisher "Windows Power Manager" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- U. Logical Drive / Storage Mount, Unmount & Low Disk Space (every 8 cycles) ---
    if ($Settings.LogDriveStorage -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            $curDrives = @{}
            foreach ($ld in (Get-CimInstance Win32_LogicalDisk -ErrorAction SilentlyContinue)) {
                if ($ld.DeviceID) {
                    $freeGb = if ($ld.FreeSpace) { [math]::Round($ld.FreeSpace / 1GB, 1) } else { 0 }
                    $curDrives[$ld.DeviceID] = @{ Vol = [string]$ld.VolumeName; FreeGb = $freeGb; Type = [int]$ld.DriveType }
                }
            }
            if ($null -eq $script:SeenDrives) {
                $script:SeenDrives = $curDrives
            } else {
                foreach ($did in $curDrives.Keys) {
                    if (-not $script:SeenDrives.ContainsKey($did)) {
                        $dInfo = $curDrives[$did]
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "DRIVE MOUNTED" `
                            -Title "Drive mounted: $did ($($dInfo.Vol)) - $($dInfo.FreeGb) GB free" `
                            -Subtitle "A new local, removable, or network drive became available" `
                            -Details "Drive: $did | Volume: $($dInfo.Vol) | Free: $($dInfo.FreeGb) GB" `
                            -Severity "Info" -Publisher "Windows Storage" -IsSigned $true
                    }
                }
                foreach ($oldDid in $script:SeenDrives.Keys) {
                    if (-not $curDrives.ContainsKey($oldDid)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "DRIVE EJECTED" `
                            -Title "Drive disconnected / ejected: $oldDid" `
                            -Subtitle "Storage volume was removed from the system" `
                            -Details "Drive: $oldDid" `
                            -Severity "Info" -Publisher "Windows Storage" -IsSigned $true
                    }
                }
                $script:SeenDrives = $curDrives
            }
        } catch { }
    }

    # --- V. Printer & Print Job Activity (every 6 cycles) ---
    if ($Settings.LogPrinterActivity -and ($LoopCounter % 6 -eq 0 -or $ForceSnapshot)) {
        try {
            if ($null -eq $script:SeenPrintJobs) { $script:SeenPrintJobs = @{} }
            foreach ($pj in (Get-CimInstance Win32_PrintJob -ErrorAction SilentlyContinue)) {
                $pKey = "$($pj.Name)|$($pj.JobId)"
                if (-not $script:SeenPrintJobs.ContainsKey($pKey)) {
                    $script:SeenPrintJobs[$pKey] = $true
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "PRINT JOB" `
                        -Title "Document sent to printer: $($pj.Document)" `
                        -Subtitle "Print spooler queued job #$($pj.JobId) ($($pj.TotalPages) page(s)) by $($pj.Owner)" `
                        -Details "Printer: $($pj.Name) | Status: $($pj.Status)" `
                        -Severity "Info" -Publisher "Windows Print Spooler" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- W. All Downloads Folder Activity (any file type, every 4 cycles) ---
    if ($Settings.LogBrowserDownloads -and ($LoopCounter % 4 -eq 0 -or $ForceSnapshot)) {
        try {
            $dlDir = Join-Path $env:USERPROFILE "Downloads"
            if (Test-Path $dlDir) {
                if ($null -eq $script:SeenAllDownloads) {
                    $script:SeenAllDownloads = @{}
                    foreach ($f in (Get-ChildItem -Path $dlDir -File -ErrorAction SilentlyContinue)) {
                        $script:SeenAllDownloads[$f.FullName] = $true
                    }
                } else {
                    foreach ($f in (Get-ChildItem -Path $dlDir -File -ErrorAction SilentlyContinue)) {
                        if (-not $script:SeenAllDownloads.ContainsKey($f.FullName)) {
                            $script:SeenAllDownloads[$f.FullName] = $true
                            if ($f.Extension -notmatch "^\.(crdownload|part|tmp)$") {
                                $kb = [math]::Round($f.Length / 1KB, 1)
                                Emit-ActivityEvent -Category "SYSTEM" -Badge "DOWNLOAD" `
                                    -Title "New file saved in Downloads: $($f.Name)" `
                                    -Subtitle "Browser or app downloaded a $($f.Extension) file ($kb KB)" `
                                    -Details "Path: $($f.FullName) | Size: $kb KB" `
                                    -Severity "Info" -ProcessPath $f.FullName -Publisher "Windows Downloads" -IsSigned $true
                            }
                        }
                    }
                }
            }
        } catch { }
    }

    # --- X. High CPU Usage Spikes (> 85%, every 6 cycles, rate-limited 60s) ---
    if ($Settings.LogCpuSpikes -and ($LoopCounter % 6 -eq 0)) {
        try {
            $cpuLoad = [int](Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Measure-Object -Property LoadPercentage -Average).Average
            if ($cpuLoad -ge 85 -and ($null -eq $script:LastCpuSpikeUtc -or ([DateTime]::UtcNow - $script:LastCpuSpikeUtc).TotalSeconds -ge 60)) {
                $script:LastCpuSpikeUtc = [DateTime]::UtcNow
                $topCpu = Get-Process -ErrorAction SilentlyContinue | Sort-Object CPU -Descending | Select-Object -First 1
                $topName = if ($topCpu) { "$($topCpu.ProcessName).exe (PID $($topCpu.Id))" } else { "System" }
                Emit-ActivityEvent -Category "SYSTEM" -Badge "CPU SPIKE" `
                    -Title "High CPU usage spike detected: $cpuLoad% (Top: $topName)" `
                    -Subtitle "Processor load exceeded 85% threshold" `
                    -Details "CPU Load: $cpuLoad% | Top Consumer: $topName" `
                    -Severity "Warning" -ProcessName $(if ($topCpu) { "$($topCpu.ProcessName).exe" } else { "" }) `
                    -ProcessId $(if ($topCpu) { [int]$topCpu.Id } else { 0 }) -Publisher "Windows Performance Monitor" -IsSigned $true
            }
        } catch { }
    }

    # --- Y. High RAM Usage Spikes (> 85%, every 8 cycles, rate-limited 60s) ---
    if ($Settings.LogMemorySpikes -and ($LoopCounter % 8 -eq 0)) {
        try {
            $osMem = Get-CimInstance Win32_OperatingSystem -ErrorAction SilentlyContinue
            if ($osMem -and $osMem.TotalVisibleMemorySize -gt 0) {
                $usedPct = [int][math]::Round((($osMem.TotalVisibleMemorySize - $osMem.FreePhysicalMemory) * 100.0) / $osMem.TotalVisibleMemorySize)
                if ($usedPct -ge 85 -and ($null -eq $script:LastRamSpikeUtc -or ([DateTime]::UtcNow - $script:LastRamSpikeUtc).TotalSeconds -ge 60)) {
                    $script:LastRamSpikeUtc = [DateTime]::UtcNow
                    $topRam = Get-Process -ErrorAction SilentlyContinue | Sort-Object WorkingSet64 -Descending | Select-Object -First 1
                    $ramMb = if ($topRam) { [math]::Round($topRam.WorkingSet64 / 1MB, 0) } else { 0 }
                    $topName = if ($topRam) { "$($topRam.ProcessName).exe ($ramMb MB)" } else { "System" }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "RAM SPIKE" `
                        -Title "High memory usage spike detected: $usedPct% (Top: $topName)" `
                        -Subtitle "Physical RAM usage exceeded 85% threshold" `
                        -Details "RAM Load: $usedPct% | Top Consumer: $topName" `
                        -Severity "Warning" -ProcessName $(if ($topRam) { "$($topRam.ProcessName).exe" } else { "" }) `
                        -ProcessId $(if ($topRam) { [int]$topRam.Id } else { 0 }) -Publisher "Windows Memory Manager" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- Z. New UDP Listeners / Sockets (every 8 cycles) ---
    if ($Settings.LogUdpSockets -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            if ($null -eq $script:SeenUdp) { $script:SeenUdp = @{} }
            $udpLines = & netstat.exe -ano -p UDP 2>$null
            $firstRun = ($script:SeenUdp.Count -eq 0)
            foreach ($ul in $udpLines) {
                $ut = $ul.Trim()
                if ($ut -match '^UDP\s+(\S+)\s+\*:\*\s+(\d+)$') {
                    $uBind = $Matches[1]; $uPid = [int]$Matches[2]
                    $uKey = "$uPid|$uBind"
                    if (-not $script:SeenUdp.ContainsKey($uKey)) {
                        $script:SeenUdp[$uKey] = $true
                        if (-not $firstRun -and $uPid -ne $SelfPid -and $uPid -ne $ParentSelfPid) {
                            $uProc = if ($CurrentProcs.ContainsKey($uPid)) { "$($CurrentProcs[$uPid].Name).exe" } else { "PID $uPid" }
                            Emit-ActivityEvent -Category "NETWORK" -Badge "UDP SOCKET" `
                                -Title "$uProc opened UDP endpoint on $uBind" `
                                -Subtitle "New background UDP socket bound by process" `
                                -Details "PID: $uPid | Bind: $uBind" `
                                -Severity "Info" -ProcessId $uPid -ProcessName $uProc -Publisher "Windows Networking" -IsSigned $true
                        }
                    }
                }
            }
        } catch { }
    }

    # --- AA. Windows hosts File Modification Watcher (every 8 cycles) ---
    if ($Settings.LogHostsFileChanges -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            $hostsPath = Join-Path $env:SystemRoot "System32\drivers\etc\hosts"
            if (Test-Path $hostsPath) {
                $hFi = Get-Item $hostsPath -ErrorAction SilentlyContinue
                if ($null -eq $script:LastHostsWriteUtc) {
                    $script:LastHostsWriteUtc = $hFi.LastWriteTimeUtc
                } elseif ($hFi.LastWriteTimeUtc -ne $script:LastHostsWriteUtc) {
                    $script:LastHostsWriteUtc = $hFi.LastWriteTimeUtc
                    Emit-ActivityEvent -Category "SECURITY" -Badge "HOSTS MODIFIED" `
                        -Title "Windows DNS hosts file was modified!" `
                        -Subtitle "Changes to drivers\etc\hosts can redirect or block domain traffic" `
                        -Details "Path: $hostsPath | Size: $($hFi.Length) bytes" `
                        -Severity "Warning" -ProcessPath $hostsPath -Publisher "Windows DNS Resolver" -IsSigned $false
                }
            }
        } catch { }
    }

    # --- AB. System Proxy & VPN Settings Changes (every 8 cycles) ---
    if ($Settings.LogProxyVpnChanges -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            $inetKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings"
            if (Test-Path $inetKey) {
                $iprop = Get-ItemProperty $inetKey -ErrorAction SilentlyContinue
                $pSig = "$($iprop.ProxyEnable)|$($iprop.ProxyServer)|$($iprop.AutoConfigURL)"
                if ($null -eq $script:LastProxySig) {
                    $script:LastProxySig = $pSig
                } elseif ($pSig -ne $script:LastProxySig) {
                    $script:LastProxySig = $pSig
                    $pState = if ($iprop.ProxyEnable -eq 1) { "ENABLED ($($iprop.ProxyServer))" } else { "DISABLED" }
                    Emit-ActivityEvent -Category "SECURITY" -Badge "PROXY / VPN" `
                        -Title "Windows system proxy configuration changed: $pState" `
                        -Subtitle "Internet Settings proxy or PAC auto-config URL was updated" `
                        -Details "ProxyEnable: $($iprop.ProxyEnable) | Server: $($iprop.ProxyServer) | PAC: $($iprop.AutoConfigURL)" `
                        -Severity "Warning" -Publisher "Windows Internet Settings" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- AC. Environment Variable (PATH / User Env) Changes (every 12 cycles) ---
    if ($Settings.LogEnvVarChanges -and ($LoopCounter % 12 -eq 0 -or $ForceSnapshot)) {
        try {
            $uEnv = Get-ItemProperty "HKCU:\Environment" -ErrorAction SilentlyContinue
            $mPath = (Get-ItemProperty "HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment" -ErrorAction SilentlyContinue).Path
            $envSig = "$($uEnv.Path)|$mPath"
            if ($null -eq $script:LastEnvSig) {
                $script:LastEnvSig = $envSig
            } elseif ($envSig -ne $script:LastEnvSig) {
                $script:LastEnvSig = $envSig
                Emit-ActivityEvent -Category "SECURITY" -Badge "ENV CHANGED" `
                    -Title "Windows PATH / Environment variables were modified" `
                    -Subtitle "User or system environment configuration changed in registry" `
                    -Details "Registry: HKCU\Environment / Session Manager\Environment" `
                    -Severity "Warning" -Publisher "Windows Environment" -IsSigned $true
            }
        } catch { }
    }

    # --- AD. Local Users & Administrators Group Changes (every 15 cycles) ---
    if ($Settings.LogLocalUsersGroups -and ($LoopCounter % 15 -eq 0 -or $ForceSnapshot)) {
        try {
            $users = @((Get-CimInstance Win32_UserAccount -Filter "LocalAccount = True" -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name) | Sort-Object)
            $uSig = $users -join ","
            if ($null -eq $script:LastUsersSig) {
                $script:LastUsersSig = $uSig
            } elseif ($uSig -and $uSig -ne $script:LastUsersSig) {
                $script:LastUsersSig = $uSig
                Emit-ActivityEvent -Category "SECURITY" -Badge "USER ACCOUNT" `
                    -Title "Local Windows user accounts list changed" `
                    -Subtitle "A local Windows account was added, renamed, or removed" `
                    -Details "Current Local Accounts: $uSig" `
                    -Severity "Warning" -Publisher "Windows Security Accounts" -IsSigned $true
            }
        } catch { }
    }

    # --- AE. Remote Desktop (RDP) & Active Login Sessions (every 12 cycles) ---
    if ($Settings.LogRemoteDesktopSessions -and ($LoopCounter % 12 -eq 0 -or $ForceSnapshot)) {
        try {
            $sessOut = (& qwinsta.exe 2>$null | Out-String).Trim()
            if ($null -eq $script:LastSessionSig) {
                $script:LastSessionSig = $sessOut
            } elseif ($sessOut -and $sessOut -ne $script:LastSessionSig) {
                $script:LastSessionSig = $sessOut
                $hasRdp = ($sessOut -match '(?i)rdp-tcp')
                Emit-ActivityEvent -Category "SECURITY" -Badge $(if ($hasRdp) { "RDP SESSION" } else { "SESSION" }) `
                    -Title $(if ($hasRdp) { "Remote Desktop (RDP) session state changed" } else { "Windows user login/session state changed" }) `
                    -Subtitle "Active Windows Terminal Services session table updated" `
                    -Details ($sessOut -replace '\r?\n', ' | ') `
                    -Severity $(if ($hasRdp) { "Warning" } else { "Info" }) -Publisher "Windows Session Manager" -IsSigned $true
            }
        } catch { }
    }

    # --- AF. SMB Network Shared Folders Added/Removed (every 15 cycles) ---
    if ($Settings.LogSharedFolders -and ($LoopCounter % 15 -eq 0 -or $ForceSnapshot)) {
        try {
            $curShares = @{}
            foreach ($sh in (Get-CimInstance Win32_Share -ErrorAction SilentlyContinue)) {
                if ($sh.Name) { $curShares[$sh.Name] = [string]$sh.Path }
            }
            if ($null -eq $script:SeenShares) {
                $script:SeenShares = $curShares
            } else {
                foreach ($sn in $curShares.Keys) {
                    if (-not $script:SeenShares.ContainsKey($sn)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "SMB SHARE" `
                            -Title "New network shared folder created: \\$env:COMPUTERNAME\$sn" `
                            -Subtitle "Folder is now shared over the network ($($curShares[$sn]))" `
                            -Details "Share: $sn | Path: $($curShares[$sn])" `
                            -Severity "Warning" -ProcessPath $curShares[$sn] -Publisher "Windows File Sharing" -IsSigned $true
                    }
                }
                $script:SeenShares = $curShares
            }
        } catch { }
    }

    # --- AG. Recycle Bin Activity (every 8 cycles) ---
    if ($Settings.LogRecycleBinActivity -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            $rbDir = "C:\`$Recycle.Bin"
            if (Test-Path $rbDir) {
                $rbCount = (Get-ChildItem -Path $rbDir -Recurse -Force -File -ErrorAction SilentlyContinue | Measure-Object).Count
                if ($null -eq $script:LastRbCount) {
                    $script:LastRbCount = $rbCount
                } elseif ($rbCount -ne $script:LastRbCount) {
                    $diff = $rbCount - $script:LastRbCount
                    $script:LastRbCount = $rbCount
                    $rbTitle = if ($diff -gt 0) { "File(s) moved to Recycle Bin (+$diff item(s))" } else { "Recycle Bin items cleared/restored ($diff item(s))" }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "RECYCLE BIN" `
                        -Title $rbTitle `
                        -Subtitle "Windows Recycle Bin file count changed (Total tracked: $rbCount)" `
                        -Details "Delta: $diff | Current Items: $rbCount" `
                        -Severity "Info" -Publisher "Windows Explorer" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- AH. Windows Recent Files / Quick Access Shortcuts (every 6 cycles) ---
    if ($Settings.LogRecentDocsActivity -and ($LoopCounter % 6 -eq 0 -or $ForceSnapshot)) {
        try {
            $recDir = Join-Path $env:APPDATA "Microsoft\Windows\Recent"
            if (Test-Path $recDir) {
                if ($null -eq $script:SeenRecent) {
                    $script:SeenRecent = @{}
                    foreach ($rf in (Get-ChildItem -Path $recDir -Filter "*.lnk" -File -ErrorAction SilentlyContinue)) {
                        $script:SeenRecent[$rf.Name] = $rf.LastWriteTimeUtc
                    }
                } else {
                    foreach ($rf in (Get-ChildItem -Path $recDir -Filter "*.lnk" -File -ErrorAction SilentlyContinue)) {
                        if (-not $script:SeenRecent.ContainsKey($rf.Name) -or $script:SeenRecent[$rf.Name] -ne $rf.LastWriteTimeUtc) {
                            $script:SeenRecent[$rf.Name] = $rf.LastWriteTimeUtc
                            $docName = $rf.Name -replace '\.lnk$',''
                            Emit-ActivityEvent -Category "APP" -Badge "RECENT FILE" `
                                -Title "Document / folder opened: $docName" `
                                -Subtitle "Windows Quick Access recorded recent file activity" `
                                -Details "Shortcut: $($rf.FullName)" `
                                -Severity "Info" -ProcessPath $rf.FullName -Publisher "Windows Shell" -IsSigned $true
                        }
                    }
                }
            }
        } catch { }
    }

    # --- AI. Windows Power Plan Scheme Changes (every 12 cycles) ---
    if ($Settings.LogPowerPlanChanges -and ($LoopCounter % 12 -eq 0 -or $ForceSnapshot)) {
        try {
            $planLine = (& powercfg.exe /getactivescheme 2>$null | Out-String).Trim()
            if ($null -eq $script:LastPowerPlan) {
                $script:LastPowerPlan = $planLine
            } elseif ($planLine -and $planLine -ne $script:LastPowerPlan) {
                $script:LastPowerPlan = $planLine
                Emit-ActivityEvent -Category "SYSTEM" -Badge "POWER PLAN" `
                    -Title "Windows Power Plan switched" `
                    -Subtitle $planLine `
                    -Details "Active Scheme: $planLine" `
                    -Severity "Info" -Publisher "Windows Powercfg" -IsSigned $true
            }
        } catch { }
    }

    # --- AJ. System Clock / Timezone Jumps (every 10 cycles) ---
    if ($Settings.LogSystemTimeChanges -and ($LoopCounter % 10 -eq 0)) {
        try {
            $curTz = [System.TimeZoneInfo]::Local.Id
            if ($null -eq $script:LastTzId) {
                $script:LastTzId = $curTz
            } elseif ($curTz -ne $script:LastTzId) {
                $oldTz = $script:LastTzId
                $script:LastTzId = $curTz
                Emit-ActivityEvent -Category "SYSTEM" -Badge "TIMEZONE" `
                    -Title "System timezone changed from '$oldTz' to '$curTz'" `
                    -Subtitle "Windows regional time configuration was modified" `
                    -Details "Old: $oldTz -> New: $curTz" `
                    -Severity "Info" -Publisher "Windows Time Service" -IsSigned $true
            }
        } catch { }
    }

    # --- AK. Loaded Windows Kernel Drivers Start/Stop Transitions (every 18 cycles) ---
    if ($Settings.LogKernelDrivers -and ($LoopCounter % 18 -eq 0 -or $ForceSnapshot)) {
        try {
            $curDrv = @{}
            foreach ($drv in (Get-CimInstance Win32_SystemDriver -ErrorAction SilentlyContinue)) {
                if ($drv.Name) { $curDrv[$drv.Name] = [string]$drv.State }
            }
            if ($null -eq $script:SeenDrivers) {
                $script:SeenDrivers = $curDrv
            } else {
                foreach ($dn in $curDrv.Keys) {
                    if (-not $script:SeenDrivers.ContainsKey($dn)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "DRIVER LOADED" `
                            -Title "New Windows kernel driver registered: $dn ($($curDrv[$dn]))" `
                            -Subtitle "A new system driver appeared in Win32_SystemDriver" `
                            -Details "Driver: $dn | State: $($curDrv[$dn])" `
                            -Severity "Warning" -Publisher "Windows Kernel" -IsSigned $true
                    } elseif ($script:SeenDrivers[$dn] -ne $curDrv[$dn]) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "KERNEL DRIVER" `
                            -Title "Kernel driver '$dn' changed from $($script:SeenDrivers[$dn]) to $($curDrv[$dn])" `
                            -Subtitle "Windows kernel driver state transitioned" `
                            -Details "Driver: $dn | State: $($script:SeenDrivers[$dn]) -> $($curDrv[$dn])" `
                            -Severity "Info" -Publisher "Windows Kernel" -IsSigned $true
                    }
                }
                $script:SeenDrivers = $curDrv
            }
        } catch { }
    }

    # --- AL. Continuous CPU Full Telemetry (Load %, Clock MHz, Cores & Top Processes) ---
    if ($Settings.LogCpuEveryPart -and ($LoopCounter % 20 -eq 0 -or $ForceSnapshot)) {
        try {
            $cpuObj = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($cpuObj) {
                $loadPct = [int]$cpuObj.LoadPercentage
                $clkMhz  = [int]$cpuObj.CurrentClockSpeed
                $cores   = [int]$cpuObj.NumberOfLogicalProcessors
                $topList = @()
                foreach ($tp in (Get-Process -ErrorAction SilentlyContinue | Sort-Object CPU -Descending | Select-Object -First 3)) {
                    $topList += "$($tp.ProcessName) ($([math]::Round($tp.CPU,1))s)"
                }
                $topStr = $topList -join ", "
                $lastLoad = if ($null -ne $script:LastFullCpuPct) { [int]$script:LastFullCpuPct } else { -100 }
                $delta = [math]::Abs($loadPct - $lastLoad)
                if ($ForceSnapshot -or $delta -ge 10 -or ($LoopCounter % 40 -eq 0)) {
                    $script:LastFullCpuPct = $loadPct
                    $sev = if ($loadPct -ge 80) { "Warning" } else { "Info" }
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "CPU TELEMETRY" `
                        -Title "CPU Load: $loadPct% @ $clkMhz MHz ($cores logical cores)" `
                        -Subtitle "Top CPU processes: $topStr" `
                        -Details "Processor: $($cpuObj.Name) | Load: $loadPct% | Clock: $clkMhz MHz" `
                        -Severity $sev -Publisher "Hardware Telemetry" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- AM. GPU / Graphics Adapter Load & VRAM Telemetry ---
    if ($Settings.LogGpuActivity -and ($LoopCounter % 24 -eq 0 -or $ForceSnapshot)) {
        try {
            $gpuLoad = $null
            $samples = (Get-Counter '\GPU Engine(*)\Utilization Percentage' -ErrorAction SilentlyContinue).CounterSamples
            if ($samples) {
                $sumVal = 0.0
                foreach ($sm in $samples) { $sumVal += [double]$sm.CookedValue }
                $gpuLoad = [math]::Min(100, [math]::Round($sumVal, 1))
            }
            $gpuCard = Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue | Select-Object -First 1
            $gpuName = if ($gpuCard -and $gpuCard.Name) { [string]$gpuCard.Name } else { "Display Adapter" }
            $vramGb  = if ($gpuCard -and $gpuCard.AdapterRAM -gt 0) { [math]::Round($gpuCard.AdapterRAM / 1GB, 1) } else { 0 }
            $lastGpu = if ($null -ne $script:LastGpuLoad) { [double]$script:LastGpuLoad } else { -100.0 }
            $curVal  = if ($null -ne $gpuLoad) { [double]$gpuLoad } else { 0.0 }
            if ($ForceSnapshot -or [math]::Abs($curVal - $lastGpu) -ge 12 -or ($LoopCounter % 48 -eq 0)) {
                $script:LastGpuLoad = $curVal
                $loadLabel = if ($null -ne $gpuLoad) { "$gpuLoad% active" } else { "Active" }
                Emit-ActivityEvent -Category "SYSTEM" -Badge "GPU ACTIVITY" `
                    -Title "GPU: $gpuName ($loadLabel)" `
                    -Subtitle "Graphics adapter telemetry and display engine utilization" `
                    -Details "Adapter: $gpuName | Load: $loadLabel | VRAM: $vramGb GB" `
                    -Severity "Info" -Publisher "Hardware Telemetry" -IsSigned $true
            }
        } catch { }
    }

    # --- AN. Disk Drive Read/Write I/O Throughput ---
    if ($Settings.LogDiskIoActivity -and ($LoopCounter % 22 -eq 0 -or $ForceSnapshot)) {
        try {
            $diskPerf = Get-CimInstance Win32_PerfFormattedData_PerfDisk_PhysicalDisk -Filter "Name='_Total'" -ErrorAction SilentlyContinue | Select-Object -First 1
            if ($diskPerf) {
                $readMb  = [math]::Round(([double]$diskPerf.DiskReadBytesPersec) / 1MB, 2)
                $writeMb = [math]::Round(([double]$diskPerf.DiskWriteBytesPersec) / 1MB, 2)
                $busyPct = [int]$diskPerf.PercentDiskTime
                if ($ForceSnapshot -or $busyPct -ge 15 -or ($readMb + $writeMb) -ge 2.0 -or ($LoopCounter % 44 -eq 0)) {
                    Emit-ActivityEvent -Category "SYSTEM" -Badge "DISK I/O" `
                        -Title "Disk Activity: $busyPct% busy | Read $readMb MB/s | Write $writeMb MB/s" `
                        -Subtitle "Physical disk storage read/write throughput across all drives" `
                        -Details "Active Time: $busyPct% | Read: $readMb MB/s | Write: $writeMb MB/s | Queue: $($diskPerf.CurrentDiskQueueLength)" `
                        -Severity $(if ($busyPct -ge 85) { "Warning" } else { "Info" }) -Publisher "Hardware Telemetry" -IsSigned $true
                }
            }
        } catch { }
    }

    # --- AO. Network Adapter Bandwidth Throughput (Download / Upload) ---
    if ($Settings.LogNetBandwidth -and ($LoopCounter % 22 -eq 0 -or $ForceSnapshot)) {
        try {
            $nics = Get-CimInstance Win32_PerfFormattedData_Tcpip_NetworkInterface -ErrorAction SilentlyContinue
            $rxBytes = 0.0; $txBytes = 0.0; $topNic = ""
            $maxNicTotal = -1.0
            foreach ($nic in $nics) {
                $r = [double]$nic.BytesReceivedPersec
                $t = [double]$nic.BytesSentPersec
                $rxBytes += $r; $txBytes += $t
                if (($r + $t) -gt $maxNicTotal) { $maxNicTotal = ($r + $t); $topNic = [string]$nic.Name }
            }
            $rxKb = [math]::Round($rxBytes / 1KB, 1)
            $txKb = [math]::Round($txBytes / 1KB, 1)
            if ($ForceSnapshot -or ($rxKb + $txKb) -ge 50 -or ($LoopCounter % 44 -eq 0)) {
                Emit-ActivityEvent -Category "NETWORK" -Badge "NET BANDWIDTH" `
                    -Title "Network Throughput: Down $rxKb KB/s | Up $txKb KB/s" `
                    -Subtitle "Active interface: $topNic" `
                    -Details "Download: $rxKb KB/s | Upload: $txKb KB/s | Primary NIC: $topNic" `
                    -Severity "Info" -Publisher "Network Telemetry" -IsSigned $true
            }
        } catch { }
    }

    # --- AP. Windows System Switches & ON/OFF Toggles (Dark Mode, Airplane, Game Mode, Transparency, Clipboard) ---
    if ($Settings.LogSystemToggles -and ($LoopCounter % 5 -eq 0 -or $ForceSnapshot)) {
        try {
            $swState = @{}
            $pers = Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize" -ErrorAction SilentlyContinue
            if ($pers) {
                if ($null -ne $pers.AppsUseLightTheme)    { $swState["Windows Dark Mode (Apps)"]   = if ($pers.AppsUseLightTheme -eq 0) { "ON" } else { "OFF" } }
                if ($null -ne $pers.SystemUsesLightTheme) { $swState["Windows Dark Mode (System)"] = if ($pers.SystemUsesLightTheme -eq 0) { "ON" } else { "OFF" } }
                if ($null -ne $pers.EnableTransparency)   { $swState["Transparency Effects"]       = if ($pers.EnableTransparency -eq 1) { "ON" } else { "OFF" } }
            }
            $gm = Get-ItemProperty -Path "HKCU:\Software\Microsoft\GameBar" -ErrorAction SilentlyContinue
            if ($gm -and $null -ne $gm.AutoGameModeEnabled) {
                $swState["Windows Game Mode"] = if ($gm.AutoGameModeEnabled -eq 1) { "ON" } else { "OFF" }
            }
            $cb = Get-ItemProperty -Path "HKCU:\Software\Microsoft\Clipboard" -ErrorAction SilentlyContinue
            if ($cb -and $null -ne $cb.EnableClipboardHistory) {
                $swState["Clipboard History"] = if ($cb.EnableClipboardHistory -eq 1) { "ON" } else { "OFF" }
            }
            $radio = Get-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\RadioManagement\SystemRadioState" -ErrorAction SilentlyContinue
            if ($radio -and $null -ne $radio.'(default)') {
                $swState["Airplane Mode"] = if ($radio.'(default)' -eq 1) { "ON" } else { "OFF" }
            }
            $notif = Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\PushNotifications" -ErrorAction SilentlyContinue
            if ($notif -and $null -ne $notif.ToastEnabled) {
                $swState["Windows Notifications"] = if ($notif.ToastEnabled -eq 1) { "ON" } else { "OFF" }
            }

            if ($null -eq $script:SeenSysToggles) {
                $script:SeenSysToggles = $swState
            } else {
                foreach ($k in $swState.Keys) {
                    if ($script:SeenSysToggles.ContainsKey($k) -and $script:SeenSysToggles[$k] -ne $swState[$k]) {
                        $newVal = $swState[$k]
                        $badgeLabel = if ($newVal -eq "ON") { "SWITCH ON" } else { "SWITCH OFF" }
                        Emit-ActivityEvent -Category "SYSTEM" -Badge $badgeLabel `
                            -Title "Windows Toggle '$k' switched $newVal" `
                            -Subtitle "System setting toggle changed from $($script:SeenSysToggles[$k]) to $newVal" `
                            -Details "Switch: $k | Previous: $($script:SeenSysToggles[$k]) -> Current: $newVal" `
                            -Severity "Info" -Publisher "Windows Settings" -IsSigned $true
                    }
                }
                $script:SeenSysToggles = $swState
            }
        } catch { }
    }

    # --- AQ. Hardware Thermal & Temperature Sensors ---
    if ($Settings.LogThermalSensors -and ($LoopCounter % 30 -eq 0 -or $ForceSnapshot)) {
        try {
            $zones = Get-CimInstance -Namespace "root\WMI" -ClassName "MSAcpi_ThermalZoneTemperature" -ErrorAction SilentlyContinue
            if ($zones) {
                $temps = @()
                $maxC = 0.0
                foreach ($z in $zones) {
                    if ($z.CurrentTemperature -gt 2000) {
                        $c = [math]::Round(($z.CurrentTemperature / 10.0) - 273.15, 1)
                        $f = [math]::Round(($c * 9.0 / 5.0) + 32.0, 1)
                        if ($c -gt $maxC) { $maxC = $c }
                        $temps += "${c}C (${f}F)"
                    }
                }
                if ($temps.Count -gt 0) {
                    $tempStr = $temps -join ", "
                    $lastC = if ($null -ne $script:LastThermalMaxC) { [double]$script:LastThermalMaxC } else { -100.0 }
                    if ($ForceSnapshot -or [math]::Abs($maxC - $lastC) -ge 4.0 -or ($LoopCounter % 60 -eq 0)) {
                        $script:LastThermalMaxC = $maxC
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "THERMAL SENSOR" `
                            -Title "System Thermal Zones: $tempStr" `
                            -Subtitle "ACPI hardware temperature telemetry across motherboard/CPU zones" `
                            -Details "Peak Temp: ${maxC}C | Zones: $tempStr" `
                            -Severity $(if ($maxC -ge 85) { "Warning" } else { "Info" }) -Publisher "Hardware Telemetry" -IsSigned $true
                    }
                }
            }
        } catch { }
    }

    # --- AR. Browser Extensions Installed / Removed (Chrome, Edge, Brave) ---
    if ($Settings.LogBrowserExtensions -and ($LoopCounter % 25 -eq 0 -or $ForceSnapshot)) {
        try {
            $extRoots = @(
                @{ Name="Chrome"; Path=(Join-Path $env:LOCALAPPDATA "Google\Chrome\User Data\Default\Extensions") },
                @{ Name="Edge";   Path=(Join-Path $env:LOCALAPPDATA "Microsoft\Edge\User Data\Default\Extensions") },
                @{ Name="Brave";  Path=(Join-Path $env:LOCALAPPDATA "BraveSoftware\Brave-Browser\User Data\Default\Extensions") }
            )
            $curExt = @{}
            foreach ($er in $extRoots) {
                if (Test-Path $er.Path) {
                    foreach ($dir in (Get-ChildItem -Path $er.Path -Directory -ErrorAction SilentlyContinue)) {
                        $curExt["$($er.Name):$($dir.Name)"] = $dir.FullName
                    }
                }
            }
            if ($null -eq $script:SeenBrowserExts) {
                $script:SeenBrowserExts = $curExt
            } else {
                foreach ($k in $curExt.Keys) {
                    if (-not $script:SeenBrowserExts.ContainsKey($k)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "BROWSER EXT" `
                            -Title "Browser extension installed: $k" `
                            -Subtitle "New extension folder added to Chromium browser profile" `
                            -Details "Extension: $k | Path: $($curExt[$k])" `
                            -Severity "Warning" -Publisher "Browser Extension" -IsSigned $false
                    }
                }
                foreach ($k in $script:SeenBrowserExts.Keys) {
                    if (-not $curExt.ContainsKey($k)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "BROWSER EXT" `
                            -Title "Browser extension removed: $k" `
                            -Subtitle "Extension folder removed from browser profile" `
                            -Details "Extension: $k" -Severity "Info" -Publisher "Browser Extension" -IsSigned $true
                    }
                }
                $script:SeenBrowserExts = $curExt
            }
        } catch { }
    }

    # --- AS. Windows Trusted Root Certificate Store Changes ---
    if ($Settings.LogWindowsCertificates -and ($LoopCounter % 32 -eq 0 -or $ForceSnapshot)) {
        try {
            $curCerts = @{}
            foreach ($c in (Get-ChildItem -Path "Cert:\CurrentUser\Root","Cert:\LocalMachine\Root" -ErrorAction SilentlyContinue)) {
                if ($c.Thumbprint) { $curCerts[$c.Thumbprint] = [string]$c.Subject }
            }
            if ($null -eq $script:SeenRootCerts) {
                $script:SeenRootCerts = $curCerts
            } else {
                foreach ($tp in $curCerts.Keys) {
                    if (-not $script:SeenRootCerts.ContainsKey($tp)) {
                        Emit-ActivityEvent -Category "SECURITY" -Badge "ROOT CERT" `
                            -Title "New Trusted Root Certificate installed: $($curCerts[$tp])" `
                            -Subtitle "A new root CA certificate was added to Windows Certificate Store" `
                            -Details "Thumbprint: $tp | Subject: $($curCerts[$tp])" `
                            -Severity "Warning" -Publisher "Windows Certificates" -IsSigned $false
                    }
                }
                $script:SeenRootCerts = $curCerts
            }
        } catch { }
    }

    # --- AT. Windows Defender Exclusions Tampering Monitor ---
    if ($Settings.LogDefenderExclusions -and ($LoopCounter % 28 -eq 0 -or $ForceSnapshot)) {
        try {
            $mp = Get-MpPreference -ErrorAction SilentlyContinue
            if ($mp) {
                $exclSig = (@($mp.ExclusionPath) + @($mp.ExclusionProcess) + @($mp.ExclusionExtension)) -join "|"
                if ($null -eq $script:SeenDefExcl) {
                    $script:SeenDefExcl = $exclSig
                } elseif ($script:SeenDefExcl -ne $exclSig) {
                    Emit-ActivityEvent -Category "SECURITY" -Badge "DEFENDER EXCL" `
                        -Title "Windows Defender exclusions list was modified" `
                        -Subtitle "Antivirus path, process, or extension exclusions changed" `
                        -Details "Current Exclusions: $exclSig" `
                        -Severity "Warning" -Publisher "Windows Defender" -IsSigned $false
                    $script:SeenDefExcl = $exclSig
                }
            }
        } catch { }
    }

    # --- AU. UAC / Elevated Admin Process Spawns ---
    if ($Settings.LogUacElevationEvents -and ($LoopCounter % 6 -eq 0 -or $ForceSnapshot)) {
        try {
            $uacProcs = Get-Process -Name "consent","mmc","regedit","taskmgr","diskmgmt" -ErrorAction SilentlyContinue
            $curUac = @{}
            foreach ($up in $uacProcs) { $curUac["$($up.ProcessName):$($up.Id)"] = $up.ProcessName }
            if ($null -eq $script:SeenUacProcs) {
                $script:SeenUacProcs = $curUac
            } else {
                foreach ($k in $curUac.Keys) {
                    if (-not $script:SeenUacProcs.ContainsKey($k)) {
                        $pn = $curUac[$k]
                        $label = if ($pn -eq "consent") { "Windows UAC Elevation Prompt triggered" } else { "Administrative Windows tool launched: $pn.exe" }
                        Emit-ActivityEvent -Category "SECURITY" -Badge "UAC / ADMIN" `
                            -Title $label `
                            -Subtitle "Privilege elevation or system administration utility started" `
                            -Details "Process: $pn.exe ($k)" `
                            -Severity "Warning" -ProcessName "$pn.exe" -Publisher "Microsoft Windows" -IsSigned $true
                    }
                }
                $script:SeenUacProcs = $curUac
            }
        } catch { }
    }

    # --- AV. Mapped Network Drives (Win32_MappedLogicalDisk) ---
    if ($Settings.LogMappedNetworkDrives -and ($LoopCounter % 26 -eq 0 -or $ForceSnapshot)) {
        try {
            $curMapped = @{}
            foreach ($md in (Get-CimInstance Win32_MappedLogicalDisk -ErrorAction SilentlyContinue)) {
                if ($md.DeviceID) { $curMapped[$md.DeviceID] = [string]$md.ProviderName }
            }
            if ($null -eq $script:SeenMappedDrives) {
                $script:SeenMappedDrives = $curMapped
            } else {
                foreach ($d in $curMapped.Keys) {
                    if (-not $script:SeenMappedDrives.ContainsKey($d)) {
                        Emit-ActivityEvent -Category "NETWORK" -Badge "MAPPED DRIVE" `
                            -Title "Network drive mapped: $d -> $($curMapped[$d])" `
                            -Subtitle "New remote SMB/network drive mounted on this PC" `
                            -Details "Drive: $d | Target: $($curMapped[$d])" `
                            -Severity "Info" -Publisher "Windows Storage" -IsSigned $true
                    }
                }
                foreach ($d in $script:SeenMappedDrives.Keys) {
                    if (-not $curMapped.ContainsKey($d)) {
                        Emit-ActivityEvent -Category "NETWORK" -Badge "MAPPED DRIVE" `
                            -Title "Network drive disconnected: $d" `
                            -Subtitle "Previously mapped remote drive was unmounted" `
                            -Details "Drive: $d | Previous: $($script:SeenMappedDrives[$d])" `
                            -Severity "Info" -Publisher "Windows Storage" -IsSigned $true
                    }
                }
                $script:SeenMappedDrives = $curMapped
            }
        } catch { }
    }

    # --- AW. Local LAN / ARP Neighbor Devices ---
    if ($Settings.LogArpNeighborTable -and ($LoopCounter % 30 -eq 0 -or $ForceSnapshot)) {
        try {
            $curArp = @{}
            foreach ($nb in (Get-NetNeighbor -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { $_.State -eq 'Reachable' -or $_.State -eq 'Stale' })) {
                if ($nb.IPAddress -and $nb.LinkLayerAddress -and $nb.LinkLayerAddress -ne '00-00-00-00-00-00' -and $nb.LinkLayerAddress -ne 'FF-FF-FF-FF-FF-FF') {
                    $curArp[$nb.IPAddress] = $nb.LinkLayerAddress
                }
            }
            if ($null -eq $script:SeenArpDevices) {
                $script:SeenArpDevices = $curArp
            } else {
                foreach ($ip in $curArp.Keys) {
                    if (-not $script:SeenArpDevices.ContainsKey($ip)) {
                        Emit-ActivityEvent -Category "NETWORK" -Badge "LAN DEVICE" `
                            -Title "New LAN / ARP neighbor detected: $ip" `
                            -Subtitle "Local network device MAC: $($curArp[$ip])" `
                            -Details "IP: $ip | MAC: $($curArp[$ip])" `
                            -Severity "Info" -RemoteIp $ip -Publisher "Local Network" -IsSigned $true
                    }
                }
                $script:SeenArpDevices = $curArp
            }
        } catch { }
    }

    # --- AX. Windows Optional Features / Capabilities Changes ---
    if ($Settings.LogWindowsFeatures -and ($LoopCounter % 45 -eq 0 -or $ForceSnapshot)) {
        try {
            $curFeat = @{}
            foreach ($ft in (Get-CimInstance Win32_OptionalFeature -Filter "InstallState=1" -ErrorAction SilentlyContinue)) {
                if ($ft.Name) { $curFeat[$ft.Name] = 1 }
            }
            if ($null -eq $script:SeenWinFeatures) {
                $script:SeenWinFeatures = $curFeat
            } else {
                foreach ($fn in $curFeat.Keys) {
                    if (-not $script:SeenWinFeatures.ContainsKey($fn)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "WIN FEATURE" `
                            -Title "Windows Optional Feature enabled: $fn" `
                            -Subtitle "A Windows OS component was installed or activated" `
                            -Details "Feature: $fn" -Severity "Warning" -Publisher "Microsoft Windows" -IsSigned $true
                    }
                }
                $script:SeenWinFeatures = $curFeat
            }
        } catch { }
    }

    # --- AY. Serial / COM Hardware Ports ---
    if ($Settings.LogComPortSerial -and ($LoopCounter % 20 -eq 0 -or $ForceSnapshot)) {
        try {
            $curCom = @{}
            $regCom = Get-ItemProperty -Path "HKLM:\HARDWARE\DEVICEMAP\SERIALCOMM" -ErrorAction SilentlyContinue
            if ($regCom) {
                foreach ($prop in $regCom.PSObject.Properties) {
                    if ($prop.Name -notlike "PS*") { $curCom[$prop.Value] = $prop.Name }
                }
            }
            if ($null -eq $script:SeenComPorts) {
                $script:SeenComPorts = $curCom
            } else {
                foreach ($cp in $curCom.Keys) {
                    if (-not $script:SeenComPorts.ContainsKey($cp)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "COM PORT" `
                            -Title "Serial / COM port connected: $cp" `
                            -Subtitle "Hardware serial interface attached ($($curCom[$cp]))" `
                            -Details "Port: $cp | Device: $($curCom[$cp])" -Severity "Info" -Publisher "Hardware" -IsSigned $true
                    }
                }
                foreach ($cp in $script:SeenComPorts.Keys) {
                    if (-not $curCom.ContainsKey($cp)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "COM PORT" `
                            -Title "Serial / COM port removed: $cp" `
                            -Subtitle "Hardware serial interface disconnected" `
                            -Details "Port: $cp" -Severity "Info" -Publisher "Hardware" -IsSigned $true
                    }
                }
                $script:SeenComPorts = $curCom
            }
        } catch { }
    }

    # --- AZ. Installed System & User Fonts ---
    if ($Settings.LogFontsInstalled -and ($LoopCounter % 35 -eq 0 -or $ForceSnapshot)) {
        try {
            $curFonts = @{}
            foreach ($fp in @("HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts", "HKCU:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts")) {
                $regF = Get-ItemProperty -Path $fp -ErrorAction SilentlyContinue
                if ($regF) {
                    foreach ($p in $regF.PSObject.Properties) {
                        if ($p.Name -notlike "PS*") { $curFonts[$p.Name] = [string]$p.Value }
                    }
                }
            }
            if ($null -eq $script:SeenFonts) {
                $script:SeenFonts = $curFonts
            } else {
                foreach ($fn in $curFonts.Keys) {
                    if (-not $script:SeenFonts.ContainsKey($fn)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "FONT ADDED" `
                            -Title "New font installed: $fn" `
                            -Subtitle "Font file registered in Windows Fonts" `
                            -Details "Font: $fn | File: $($curFonts[$fn])" -Severity "Info" -Publisher "Windows Fonts" -IsSigned $true
                    }
                }
                $script:SeenFonts = $curFonts
            }
        } catch { }
    }

    # --- BA. Windows Accessibility & Ease-of-Access Tools ---
    if ($Settings.LogAccessibilityTools -and ($LoopCounter % 8 -eq 0 -or $ForceSnapshot)) {
        try {
            $curAcc = @{}
            foreach ($ap in (Get-Process -Name "Magnify","Narrator","osk","TabTip","sethc" -ErrorAction SilentlyContinue)) {
                $curAcc[$ap.ProcessName] = $ap.Id
            }
            if ($null -eq $script:SeenAccTools) {
                $script:SeenAccTools = $curAcc
            } else {
                foreach ($an in $curAcc.Keys) {
                    if (-not $script:SeenAccTools.ContainsKey($an)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "ACCESSIBILITY" `
                            -Title "Accessibility tool turned ON: $an.exe" `
                            -Subtitle "Windows Ease-of-Access utility started (PID $($curAcc[$an]))" `
                            -Details "Tool: $an.exe | PID: $($curAcc[$an])" `
                            -Severity "Info" -Pid $curAcc[$an] -ProcessName "$an.exe" -Publisher "Microsoft Windows" -IsSigned $true
                    }
                }
                foreach ($an in $script:SeenAccTools.Keys) {
                    if (-not $curAcc.ContainsKey($an)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "ACCESSIBILITY" `
                            -Title "Accessibility tool turned OFF: $an.exe" `
                            -Subtitle "Windows Ease-of-Access utility closed" `
                            -Details "Tool: $an.exe" -Severity "Info" -Publisher "Microsoft Windows" -IsSigned $true
                    }
                }
                $script:SeenAccTools = $curAcc
            }
        } catch { }
    }

    # --- BB. Virtual Machines & Container Engines (WSL2, Hyper-V, Docker, VMware, VirtualBox) ---
    if ($Settings.LogVirtualMachines -and ($LoopCounter % 16 -eq 0 -or $ForceSnapshot)) {
        try {
            $curVm = @{}
            foreach ($vp in (Get-Process -Name "vmmem","vmmemWSL","wsl","vmwp","vmware-vmx","VirtualBoxVM","com.docker.backend" -ErrorAction SilentlyContinue)) {
                $curVm[$vp.ProcessName] = $vp.Id
            }
            if ($null -eq $script:SeenVmProcs) {
                $script:SeenVmProcs = $curVm
            } else {
                foreach ($vn in $curVm.Keys) {
                    if (-not $script:SeenVmProcs.ContainsKey($vn)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "VM / WSL" `
                            -Title "Virtualization / Container engine started: $vn" `
                            -Subtitle "WSL2, Hyper-V, Docker, or VM runtime became active" `
                            -Details "Engine: $vn | PID: $($curVm[$vn])" `
                            -Severity "Info" -Pid $curVm[$vn] -ProcessName "$vn.exe" -Publisher "Virtualization" -IsSigned $true
                    }
                }
                foreach ($vn in $script:SeenVmProcs.Keys) {
                    if (-not $curVm.ContainsKey($vn)) {
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "VM / WSL" `
                            -Title "Virtualization / Container engine stopped: $vn" `
                            -Subtitle "Virtual machine or container runtime exited" `
                            -Details "Engine: $vn" -Severity "Info" -Publisher "Virtualization" -IsSigned $true
                    }
                }
                $script:SeenVmProcs = $curVm
            }
        } catch { }
    }

    # --- BC. Application Crash Dumps & Minidumps ---
    if ($Settings.LogAppCrashDumps -and ($LoopCounter % 18 -eq 0 -or $ForceSnapshot)) {
        try {
            $curDumps = @{}
            foreach ($dp in @((Join-Path $env:LOCALAPPDATA "CrashDumps"), "C:\Windows\Minidump")) {
                if (Test-Path $dp) {
                    foreach ($df in (Get-ChildItem -Path $dp -Filter "*.dmp" -ErrorAction SilentlyContinue)) {
                        $curDumps[$df.FullName] = $df.Length
                    }
                }
            }
            if ($null -eq $script:SeenCrashDumps) {
                $script:SeenCrashDumps = $curDumps
            } else {
                foreach ($dfp in $curDumps.Keys) {
                    if (-not $script:SeenCrashDumps.ContainsKey($dfp)) {
                        $szMb = [math]::Round($curDumps[$dfp] / 1MB, 2)
                        Emit-ActivityEvent -Category "SYSTEM" -Badge "CRASH DUMP" `
                            -Title "New crash dump created: $(Split-Path -Leaf $dfp) ($szMb MB)" `
                            -Subtitle "Windows recorded a process or kernel crash dump" `
                            -Details "Path: $dfp | Size: $szMb MB" `
                            -Severity "Warning" -Publisher "Windows Error Reporting" -IsSigned $true
                    }
                }
                $script:SeenCrashDumps = $curDumps
            }
        } catch { }
    }

    # --- BD. Microsoft Store / UWP App Packages ---
    if ($Settings.LogWindowsStoreApps -and ($LoopCounter % 40 -eq 0 -or $ForceSnapshot)) {
        try {
            $curAppx = @{}
            foreach ($ax in (Get-AppxPackage -ErrorAction SilentlyContinue)) {
                if ($ax.Name) { $curAppx[$ax.Name] = [string]$ax.Version }
            }
            if ($null -eq $script:SeenAppxPkgs) {
                $script:SeenAppxPkgs = $curAppx
            } else {
                foreach ($an in $curAppx.Keys) {
                    if (-not $script:SeenAppxPkgs.ContainsKey($an)) {
                        Emit-ActivityEvent -Category "APP" -Badge "STORE APP" `
                            -Title "Microsoft Store app installed: $an ($($curAppx[$an]))" `
                            -Subtitle "New UWP / Store package added for current user" `
                            -Details "Package: $an | Version: $($curAppx[$an])" `
                            -Severity "Info" -Publisher "Microsoft Store" -IsSigned $true
                    } elseif ($script:SeenAppxPkgs[$an] -ne $curAppx[$an]) {
                        Emit-ActivityEvent -Category "APP" -Badge "STORE UPDATE" `
                            -Title "Microsoft Store app updated: $an ($($script:SeenAppxPkgs[$an]) -> $($curAppx[$an]))" `
                            -Subtitle "Store package updated in background" `
                            -Details "Package: $an | Version: $($script:SeenAppxPkgs[$an]) -> $($curAppx[$an])" `
                            -Severity "Info" -Publisher "Microsoft Store" -IsSigned $true
                    }
                }
                $script:SeenAppxPkgs = $curAppx
            }
        } catch { }
    }

    # --- BE. Suspicious TCP Socket States (SYN_SENT / Port-Scan Bursts) ---
    if ($Settings.LogActiveTcpStates -and ($LoopCounter % 10 -eq 0 -or $ForceSnapshot)) {
        try {
            $synList = @(Get-NetTCPConnection -State SynSent -ErrorAction SilentlyContinue)
            if ($synList.Count -ge 4) {
                $topPid = ($synList | Group-Object OwningProcess | Sort-Object Count -Descending | Select-Object -First 1)
                if ($topPid) {
                    $procObj = Get-Process -Id ([int]$topPid.Name) -ErrorAction SilentlyContinue
                    $pName = if ($procObj) { $procObj.ProcessName } else { "PID $($topPid.Name)" }
                    Emit-ActivityEvent -Category "NETWORK" -Badge "SYN BURST" `
                        -Title "High outbound SYN_SENT burst: $($synList.Count) pending connections ($pName)" `
                        -Subtitle "Multiple simultaneous outbound TCP handshakes detected" `
                        -Details "Top Process: $pName (PID $($topPid.Name)) | SYN_SENT Count: $($synList.Count)" `
                        -Severity "Warning" -Pid ([int]$topPid.Name) -ProcessName "$pName.exe" -Publisher "Network Telemetry" -IsSigned $true
                }
            }
        } catch { }
    }

    Start-Sleep -Milliseconds $Settings.PollIntervalMs
}
