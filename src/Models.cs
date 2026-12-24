using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public class AppSettings
    {
        public bool MaskIp { get; set; }
        public bool DeepHiddenMode { get; set; }
        public bool StartWithWindows { get; set; }
        public bool StartMinimizedToTray { get; set; }
        public bool MinimizeToTrayOnClose { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool AutoCheckUpdates { get; set; }
        public int PollIntervalMs { get; set; }
        public int MaxEventsInMemory { get; set; }

        // 26 Granular Windows logging module toggles
        public bool LogHiddenProcesses { get; set; }
        public bool LogAppsAndWindows { get; set; }
        public bool LogNetworkConnections { get; set; }
        public bool LogListeningPorts { get; set; }
        public bool LogDnsLookups { get; set; }
        public bool LogHardwarePrivacy { get; set; }
        public bool LogScheduledTasks { get; set; }
        public bool LogWindowsServices { get; set; }
        public bool LogFileDrops { get; set; }
        public bool LogStartupChanges { get; set; }
        public bool LogBatteryStatus { get; set; }
        public bool LogNotifications { get; set; }
        public bool LogUsbDevices { get; set; }
        public bool LogAudioBluetooth { get; set; }
        public bool LogWifiNetwork { get; set; }
        public bool LogClipboardActivity { get; set; }
        public bool LogUserFileActivity { get; set; }
        public bool LogInstalledApps { get; set; }
        public bool LogWindowsUpdates { get; set; }
        public bool LogDisplaySession { get; set; }
        public bool LogFirewallChanges { get; set; }
        public bool LogDefenderStatus { get; set; }
        public bool LogPowerSleepWake { get; set; }
        public bool LogDriveStorage { get; set; }
        public bool LogPrinterActivity { get; set; }
        public bool LogBrowserDownloads { get; set; }
        public bool LogCpuSpikes { get; set; }
        public bool LogMemorySpikes { get; set; }
        public bool LogUdpSockets { get; set; }
        public bool LogHostsFileChanges { get; set; }
        public bool LogProxyVpnChanges { get; set; }
        public bool LogEnvVarChanges { get; set; }
        public bool LogLocalUsersGroups { get; set; }
        public bool LogRemoteDesktopSessions { get; set; }
        public bool LogSharedFolders { get; set; }
        public bool LogRecycleBinActivity { get; set; }
        public bool LogRecentDocsActivity { get; set; }
        public bool LogPowerPlanChanges { get; set; }
        public bool LogSystemTimeChanges { get; set; }
        public bool LogKernelDrivers { get; set; }
        public bool LogCpuEveryPart { get; set; }
        public bool LogGpuActivity { get; set; }
        public bool LogDiskIoActivity { get; set; }
        public bool LogNetBandwidth { get; set; }
        public bool LogSystemToggles { get; set; }
        public bool LogThermalSensors { get; set; }
        public bool LogBrowserExtensions { get; set; }
        public bool LogWindowsCertificates { get; set; }
        public bool LogDefenderExclusions { get; set; }
        public bool LogUacElevationEvents { get; set; }
        public bool LogMappedNetworkDrives { get; set; }
        public bool LogArpNeighborTable { get; set; }
        public bool LogWindowsFeatures { get; set; }
        public bool LogComPortSerial { get; set; }
        public bool LogFontsInstalled { get; set; }
        public bool LogAccessibilityTools { get; set; }
        public bool LogVirtualMachines { get; set; }
        public bool LogAppCrashDumps { get; set; }
        public bool LogWindowsStoreApps { get; set; }
        public bool LogActiveTcpStates { get; set; }

        // Schedule, Quiet Hours & Security Alert settings
        public int BatteryIntervalMinutes { get; set; }
        public bool AutoPauseResumeEnabled { get; set; }
        public int AutoRunMinutes { get; set; }
        public int AutoPauseMinutes { get; set; }
        public bool AutoPauseOnLowBattery { get; set; }
        public int AutoClearMinutes { get; set; }
        public bool QuietHoursEnabled { get; set; }
        public int QuietStartHour { get; set; }
        public int QuietEndHour { get; set; }
        public bool EnableSecurityNotifications { get; set; }
        public bool AutoDismissSecurityNotifications { get; set; }

        // Display & Appearance customization
        public string AccentTheme { get; set; }
        public int WindowOpacityPercent { get; set; }
        public bool CompactCards { get; set; }
        public bool Use12HourTime { get; set; }
        public bool ShowSchematicCanvas { get; set; }
        public bool ShowVitalsStrip { get; set; }
        public bool ShowVerdictPills { get; set; }
        public bool StartPaused { get; set; }
        public bool RememberWindowBounds { get; set; }
        public double WindowWidth { get; set; }
        public double WindowHeight { get; set; }
        public double WindowLeft { get; set; }
        public double WindowTop { get; set; }

        // Persistent per-app verdicts remembered across relaunches: "SAFE", "SUSPICIOUS", "THREAT"
        public Dictionary<string, string> ProcessVerdicts { get; set; }

        public List<string> ExcludedProcesses { get; set; }

        // Ignore list: any event whose process / file name contains one of these fragments is dropped.
        public List<string> IgnoreFileNames { get; set; }

        public static List<string> DefaultIgnoreFileNames()
        {
            return new List<string> { "template", "temporarily", "temporary" };
        }

        public AppSettings()
        {
            ApplyDefaults();
        }

        public void ApplyDefaults()
        {
            MaskIp = true;
            DeepHiddenMode = true;
            StartWithWindows = false;
            StartMinimizedToTray = false;
            MinimizeToTrayOnClose = true;
            AlwaysOnTop = false;
            AutoCheckUpdates = true;
            PollIntervalMs = 900;
            MaxEventsInMemory = 800;

            LogHiddenProcesses = true;
            LogAppsAndWindows = true;
            LogNetworkConnections = true;
            LogListeningPorts = true;
            LogDnsLookups = true;
            LogHardwarePrivacy = true;
            LogScheduledTasks = true;
            LogWindowsServices = true;
            LogFileDrops = true;
            LogStartupChanges = true;
            LogBatteryStatus = true;
            LogNotifications = true;
            LogUsbDevices = true;
            LogAudioBluetooth = true;
            LogWifiNetwork = true;
            LogClipboardActivity = true;
            LogUserFileActivity = true;
            LogInstalledApps = true;
            LogWindowsUpdates = true;
            LogDisplaySession = true;
            LogFirewallChanges = true;
            LogDefenderStatus = true;
            LogPowerSleepWake = true;
            LogDriveStorage = true;
            LogPrinterActivity = true;
            LogBrowserDownloads = true;
            LogCpuSpikes = true;
            LogMemorySpikes = true;
            LogUdpSockets = true;
            LogHostsFileChanges = true;
            LogProxyVpnChanges = true;
            LogEnvVarChanges = true;
            LogLocalUsersGroups = true;
            LogRemoteDesktopSessions = true;
            LogSharedFolders = true;
            LogRecycleBinActivity = true;
            LogRecentDocsActivity = true;
            LogPowerPlanChanges = true;
            LogSystemTimeChanges = true;
            LogKernelDrivers = true;
            LogCpuEveryPart = true;
            LogGpuActivity = true;
            LogDiskIoActivity = true;
            LogNetBandwidth = true;
            LogSystemToggles = true;
            LogThermalSensors = true;
            LogBrowserExtensions = true;
            LogWindowsCertificates = true;
            LogDefenderExclusions = true;
            LogUacElevationEvents = true;
            LogMappedNetworkDrives = true;
            LogArpNeighborTable = true;
            LogWindowsFeatures = true;
            LogComPortSerial = true;
            LogFontsInstalled = true;
            LogAccessibilityTools = true;
            LogVirtualMachines = true;
            LogAppCrashDumps = true;
            LogWindowsStoreApps = true;
            LogActiveTcpStates = true;

            BatteryIntervalMinutes = 5;
            AutoPauseResumeEnabled = false;
            AutoRunMinutes = 10;
            AutoPauseMinutes = 2;
            AutoPauseOnLowBattery = false;
            AutoClearMinutes = 0;
            QuietHoursEnabled = false;
            QuietStartHour = 22;
            QuietEndHour = 7;
            EnableSecurityNotifications = true;
            AutoDismissSecurityNotifications = false;

            AccentTheme = "#D5A449";
            WindowOpacityPercent = 100;
            CompactCards = false;
            Use12HourTime = false;
            ShowSchematicCanvas = true;
            ShowVitalsStrip = true;
            ShowVerdictPills = true;
            StartPaused = false;
            RememberWindowBounds = true;
            WindowWidth = 0;
            WindowHeight = 0;
            WindowLeft = -1;
            WindowTop = -1;

            ProcessVerdicts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ExcludedProcesses = new List<string> { "AngelSystemLoggerPro", "Start-LocalLogger" };
            IgnoreFileNames = DefaultIgnoreFileNames();
        }

        public static string GetAppDataDir()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AngelSystemLoggerPro");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetSettingsPath()
        {
            return Path.Combine(GetAppDataDir(), "settings.json");
        }

        public static string GetScanTriggerPath()
        {
            return Path.Combine(GetAppDataDir(), "scan.trigger");
        }

        private static bool ReadBool(Dictionary<string, object> d, string key, bool fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            bool b;
            return bool.TryParse(Convert.ToString(d[key]), out b) ? b : fallback;
        }

        private static int ReadInt(Dictionary<string, object> d, string key, int fallback, int minVal)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            int v;
            return (int.TryParse(Convert.ToString(d[key]), out v) && v >= minVal) ? v : fallback;
        }

        private static double ReadDouble(Dictionary<string, object> d, string key, double fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            double v;
            return double.TryParse(Convert.ToString(d[key]), out v) ? v : fallback;
        }

        private static string ReadString(Dictionary<string, object> d, string key, string fallback)
        {
            if (d == null || !d.ContainsKey(key) || d[key] == null) return fallback;
            string v = Convert.ToString(d[key]);
            return string.IsNullOrWhiteSpace(v) ? fallback : v.Trim();
        }

        public static AppSettings Load()
        {
            return LoadFromFile(GetSettingsPath(), true);
        }

        public static AppSettings LoadFromFile(string path, bool createIfMissing)
        {
            AppSettings s = new AppSettings();
            try
            {
                if (File.Exists(path))
                {
                    string json = null;
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        try
                        {
                            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            using (StreamReader sr = new StreamReader(fs, System.Text.Encoding.UTF8))
                            {
                                json = sr.ReadToEnd();
                            }
                            break;
                        }
                        catch
                        {
                            System.Threading.Thread.Sleep(40);
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(json))
                    {
                        JavaScriptSerializer ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                        Dictionary<string, object> d = ser.Deserialize<Dictionary<string, object>>(json);
                        if (d != null)
                        {
                            s.MaskIp = ReadBool(d, "MaskIp", s.MaskIp);
                            s.DeepHiddenMode = ReadBool(d, "DeepHiddenMode", s.DeepHiddenMode);
                            s.StartWithWindows = ReadBool(d, "StartWithWindows", false);
                            s.StartMinimizedToTray = ReadBool(d, "StartMinimizedToTray", s.StartMinimizedToTray);
                            s.MinimizeToTrayOnClose = ReadBool(d, "MinimizeToTrayOnClose", s.MinimizeToTrayOnClose);
                            s.AlwaysOnTop = ReadBool(d, "AlwaysOnTop", s.AlwaysOnTop);
                            s.AutoCheckUpdates = ReadBool(d, "AutoCheckUpdates", s.AutoCheckUpdates);
                            s.PollIntervalMs = ReadInt(d, "PollIntervalMs", s.PollIntervalMs, 250);
                            s.MaxEventsInMemory = ReadInt(d, "MaxEventsInMemory", s.MaxEventsInMemory, 100);

                            s.LogHiddenProcesses = ReadBool(d, "LogHiddenProcesses", true);
                            s.LogAppsAndWindows = ReadBool(d, "LogAppsAndWindows", true);
                            s.LogNetworkConnections = ReadBool(d, "LogNetworkConnections", true);
                            s.LogListeningPorts = ReadBool(d, "LogListeningPorts", true);
                            s.LogDnsLookups = ReadBool(d, "LogDnsLookups", true);
                            s.LogHardwarePrivacy = ReadBool(d, "LogHardwarePrivacy", true);
                            s.LogScheduledTasks = ReadBool(d, "LogScheduledTasks", true);
                            s.LogWindowsServices = ReadBool(d, "LogWindowsServices", true);
                            s.LogFileDrops = ReadBool(d, "LogFileDrops", true);
                            s.LogStartupChanges = ReadBool(d, "LogStartupChanges", true);
                            s.LogBatteryStatus = ReadBool(d, "LogBatteryStatus", true);
                            s.LogNotifications = ReadBool(d, "LogNotifications", true);
                            s.LogUsbDevices = ReadBool(d, "LogUsbDevices", true);
                            s.LogAudioBluetooth = ReadBool(d, "LogAudioBluetooth", true);
                            s.LogWifiNetwork = ReadBool(d, "LogWifiNetwork", true);
                            s.LogClipboardActivity = ReadBool(d, "LogClipboardActivity", true);
                            s.LogUserFileActivity = ReadBool(d, "LogUserFileActivity", true);
                            s.LogInstalledApps = ReadBool(d, "LogInstalledApps", true);
                            s.LogWindowsUpdates = ReadBool(d, "LogWindowsUpdates", true);
                            s.LogDisplaySession = ReadBool(d, "LogDisplaySession", true);
                            s.LogFirewallChanges = ReadBool(d, "LogFirewallChanges", true);
                            s.LogDefenderStatus = ReadBool(d, "LogDefenderStatus", true);
                            s.LogPowerSleepWake = ReadBool(d, "LogPowerSleepWake", true);
                            s.LogDriveStorage = ReadBool(d, "LogDriveStorage", true);
                            s.LogPrinterActivity = ReadBool(d, "LogPrinterActivity", true);
                            s.LogBrowserDownloads = ReadBool(d, "LogBrowserDownloads", true);
                            s.LogCpuSpikes = ReadBool(d, "LogCpuSpikes", true);
                            s.LogMemorySpikes = ReadBool(d, "LogMemorySpikes", true);
                            s.LogUdpSockets = ReadBool(d, "LogUdpSockets", true);
                            s.LogHostsFileChanges = ReadBool(d, "LogHostsFileChanges", true);
                            s.LogProxyVpnChanges = ReadBool(d, "LogProxyVpnChanges", true);
                            s.LogEnvVarChanges = ReadBool(d, "LogEnvVarChanges", true);
                            s.LogLocalUsersGroups = ReadBool(d, "LogLocalUsersGroups", true);
                            s.LogRemoteDesktopSessions = ReadBool(d, "LogRemoteDesktopSessions", true);
                            s.LogSharedFolders = ReadBool(d, "LogSharedFolders", true);
                            s.LogRecycleBinActivity = ReadBool(d, "LogRecycleBinActivity", true);
                            s.LogRecentDocsActivity = ReadBool(d, "LogRecentDocsActivity", true);
                            s.LogPowerPlanChanges = ReadBool(d, "LogPowerPlanChanges", true);
                            s.LogSystemTimeChanges = ReadBool(d, "LogSystemTimeChanges", true);
                            s.LogKernelDrivers = ReadBool(d, "LogKernelDrivers", true);
                            s.LogCpuEveryPart = ReadBool(d, "LogCpuEveryPart", true);
                            s.LogGpuActivity = ReadBool(d, "LogGpuActivity", true);
                            s.LogDiskIoActivity = ReadBool(d, "LogDiskIoActivity", true);
                            s.LogNetBandwidth = ReadBool(d, "LogNetBandwidth", true);
                            s.LogSystemToggles = ReadBool(d, "LogSystemToggles", true);
                            s.LogThermalSensors = ReadBool(d, "LogThermalSensors", true);
                            s.LogBrowserExtensions = ReadBool(d, "LogBrowserExtensions", true);
                            s.LogWindowsCertificates = ReadBool(d, "LogWindowsCertificates", true);
                            s.LogDefenderExclusions = ReadBool(d, "LogDefenderExclusions", true);
                            s.LogUacElevationEvents = ReadBool(d, "LogUacElevationEvents", true);
                            s.LogMappedNetworkDrives = ReadBool(d, "LogMappedNetworkDrives", true);
                            s.LogArpNeighborTable = ReadBool(d, "LogArpNeighborTable", true);
                            s.LogWindowsFeatures = ReadBool(d, "LogWindowsFeatures", true);
                            s.LogComPortSerial = ReadBool(d, "LogComPortSerial", true);
                            s.LogFontsInstalled = ReadBool(d, "LogFontsInstalled", true);
                            s.LogAccessibilityTools = ReadBool(d, "LogAccessibilityTools", true);
                            s.LogVirtualMachines = ReadBool(d, "LogVirtualMachines", true);
                            s.LogAppCrashDumps = ReadBool(d, "LogAppCrashDumps", true);
                            s.LogWindowsStoreApps = ReadBool(d, "LogWindowsStoreApps", true);
                            s.LogActiveTcpStates = ReadBool(d, "LogActiveTcpStates", true);

                            s.BatteryIntervalMinutes = ReadInt(d, "BatteryIntervalMinutes", 5, 1);
                            s.AutoPauseResumeEnabled = ReadBool(d, "AutoPauseResumeEnabled", false);
                            s.AutoRunMinutes = ReadInt(d, "AutoRunMinutes", 10, 1);
                            s.AutoPauseMinutes = ReadInt(d, "AutoPauseMinutes", 2, 1);
                            s.AutoPauseOnLowBattery = ReadBool(d, "AutoPauseOnLowBattery", false);
                            s.AutoClearMinutes = ReadInt(d, "AutoClearMinutes", 0, 0);
                            s.QuietHoursEnabled = ReadBool(d, "QuietHoursEnabled", false);
                            s.QuietStartHour = ReadInt(d, "QuietStartHour", 22, 0);
                            s.QuietEndHour = ReadInt(d, "QuietEndHour", 7, 0);
                            s.EnableSecurityNotifications = ReadBool(d, "EnableSecurityNotifications", true);
                            s.AutoDismissSecurityNotifications = ReadBool(d, "AutoDismissSecurityNotifications", false);

                            s.AccentTheme = ReadString(d, "AccentTheme", "#D5A449");
                            s.WindowOpacityPercent = ReadInt(d, "WindowOpacityPercent", 100, 70);
                            s.CompactCards = ReadBool(d, "CompactCards", false);
                            s.Use12HourTime = ReadBool(d, "Use12HourTime", false);
                            s.ShowSchematicCanvas = ReadBool(d, "ShowSchematicCanvas", true);
                            s.ShowVitalsStrip = ReadBool(d, "ShowVitalsStrip", true);
                            s.ShowVerdictPills = ReadBool(d, "ShowVerdictPills", true);
                            s.StartPaused = ReadBool(d, "StartPaused", false);
                            s.RememberWindowBounds = ReadBool(d, "RememberWindowBounds", true);
                            s.WindowWidth = ReadDouble(d, "WindowWidth", 0);
                            s.WindowHeight = ReadDouble(d, "WindowHeight", 0);
                            s.WindowLeft = ReadDouble(d, "WindowLeft", -1);
                            s.WindowTop = ReadDouble(d, "WindowTop", -1);

                            s.ProcessVerdicts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                            if (d.ContainsKey("ProcessVerdicts") && d["ProcessVerdicts"] is Dictionary<string, object>)
                            {
                                Dictionary<string, object> pv = (Dictionary<string, object>)d["ProcessVerdicts"];
                                foreach (KeyValuePair<string, object> kv in pv)
                                {
                                    if (!string.IsNullOrWhiteSpace(kv.Key) && kv.Value != null)
                                        s.ProcessVerdicts[kv.Key] = Convert.ToString(kv.Value);
                                }
                            }

                            List<string> excl = new List<string>();
                            if (d.ContainsKey("ExcludedProcesses") && d["ExcludedProcesses"] != null)
                            {
                                object[] arr = d["ExcludedProcesses"] as object[];
                                System.Collections.ArrayList al = d["ExcludedProcesses"] as System.Collections.ArrayList;
                                IEnumerable<object> items = arr != null ? (IEnumerable<object>)arr : (al != null ? (IEnumerable<object>)al.ToArray() : null);
                                if (items != null)
                                {
                                    foreach (object o in items)
                                    {
                                        string name = Convert.ToString(o ?? "").Trim();
                                        if (!string.IsNullOrEmpty(name) && !excl.Exists(p => p.Equals(name, StringComparison.OrdinalIgnoreCase)))
                                            excl.Add(name);
                                    }
                                }
                            }
                            if (!excl.Exists(p => p.Equals("AngelSystemLoggerPro", StringComparison.OrdinalIgnoreCase)))
                                excl.Insert(0, "AngelSystemLoggerPro");
                            if (!excl.Exists(p => p.Equals("Start-LocalLogger", StringComparison.OrdinalIgnoreCase)))
                                excl.Insert(1, "Start-LocalLogger");
                            s.ExcludedProcesses = excl;

                            List<string> ign = new List<string>();
                            if (d.ContainsKey("IgnoreFileNames") && d["IgnoreFileNames"] != null)
                            {
                                object[] iarr = d["IgnoreFileNames"] as object[];
                                System.Collections.ArrayList ial = d["IgnoreFileNames"] as System.Collections.ArrayList;
                                IEnumerable<object> iitems = iarr != null ? (IEnumerable<object>)iarr : (ial != null ? (IEnumerable<object>)ial.ToArray() : null);
                                if (iitems != null)
                                {
                                    foreach (object o in iitems)
                                    {
                                        string frag = Convert.ToString(o ?? "").Trim();
                                        if (!string.IsNullOrEmpty(frag) && !ign.Exists(p => p.Equals(frag, StringComparison.OrdinalIgnoreCase)))
                                            ign.Add(frag);
                                    }
                                }
                                s.IgnoreFileNames = ign;
                            }
                            else
                            {
                                s.IgnoreFileNames = DefaultIgnoreFileNames();
                            }

                            return s;
                        }
                    }
                }
                else if (createIfMissing)
                {
                    s.Save();
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            SaveToFile(GetSettingsPath());
        }

        public void SaveToFile(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                JavaScriptSerializer ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                // Convert ProcessVerdicts to standard Dictionary for 100% reliable JavaScriptSerializer output
                Dictionary<string, string> plainVerdicts = new Dictionary<string, string>();
                if (ProcessVerdicts != null)
                {
                    foreach (KeyValuePair<string, string> kv in ProcessVerdicts)
                    {
                        plainVerdicts[kv.Key] = kv.Value;
                    }
                }
                Dictionary<string, string> prevRef = ProcessVerdicts;
                ProcessVerdicts = plainVerdicts;
                string json = ser.Serialize(this);
                ProcessVerdicts = prevRef;

                string tmpPath = path + ".tmp";
                File.WriteAllText(tmpPath, json, new System.Text.UTF8Encoding(false));
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    try
                    {
                        File.Copy(tmpPath, path, true);
                        try { File.Delete(tmpPath); } catch { }
                        break;
                    }
                    catch
                    {
                        System.Threading.Thread.Sleep(50);
                    }
                }
            }
            catch { }
        }
    }

    public class ActivityEventItem : INotifyPropertyChanged
    {
        public string Time { get; set; }
        public string FullTime { get; set; }
        public string Category { get; set; }
        public string Badge { get; set; }
        public string RawTitle { get; set; }
        public string RawSubtitle { get; set; }
        public string RawDetails { get; set; }
        public string Severity { get; set; }

        public int Pid { get; set; }
        public string ProcessName { get; set; }
        public string ProcessPath { get; set; }
        public string ParentChain { get; set; }
        public string CommandLine { get; set; }
        public string Publisher { get; set; }
        public bool IsSigned { get; set; }
        public string RemoteIp { get; set; }
        public int RemotePort { get; set; }

        private string _resolvedHost;
        public string ResolvedHost
        {
            get { return _resolvedHost; }
            set
            {
                if (_resolvedHost != value)
                {
                    _resolvedHost = value;
                    OnPropertyChanged("ResolvedHost");
                    OnPropertyChanged("Subtitle");
                    OnPropertyChanged("EndpointDisplay");
                }
            }
        }

        private bool _maskIp = true;
        public bool MaskIp
        {
            get { return _maskIp; }
            set
            {
                if (_maskIp != value)
                {
                    _maskIp = value;
                    OnPropertyChanged("Title");
                    OnPropertyChanged("Subtitle");
                    OnPropertyChanged("Details");
                    OnPropertyChanged("EndpointDisplay");
                }
            }
        }

        public string Title
        {
            get { return IpPrivacyHelper.ApplyIpMask(RawTitle, _maskIp); }
        }

        public string Subtitle
        {
            get
            {
                string sub = IpPrivacyHelper.ApplyIpMask(RawSubtitle, _maskIp);
                string host = IpPrivacyHelper.ApplyIpMask(_resolvedHost, _maskIp);
                if (!string.IsNullOrEmpty(host) &&
                    sub.IndexOf(host, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (RawTitle ?? "").IndexOf(host, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return string.Format("{0} • Endpoint: {1}", sub, host);
                }
                return sub;
            }
        }

        public string Details
        {
            get { return IpPrivacyHelper.ApplyIpMask(RawDetails, _maskIp); }
        }

        public string EndpointDisplay
        {
            get
            {
                if (string.IsNullOrEmpty(RemoteIp)) return "";
                string ipText = _maskIp ? "[IP MASKED]" : RemoteIp;
                if (!_maskIp && RemotePort > 0) ipText = string.Format("{0}:{1}", ipText, RemotePort);
                string host = IpPrivacyHelper.ApplyIpMask(_resolvedHost, _maskIp);
                if (!string.IsNullOrEmpty(host))
                    return string.Format("{0} ({1})", ipText, host);
                return ipText;
            }
        }

        public string TrustText
        {
            get
            {
                if (string.IsNullOrEmpty(Publisher)) return "";
                return IsSigned ? ("✓ " + Publisher) : ("⚠ " + Publisher);
            }
        }

        public Brush BadgeBackground { get; set; }
        public Brush BadgeForeground { get; set; }
        public Brush DotBrush { get; set; }
        public Brush TrustBrush { get; set; }

        private string _verdict = "SAFE";
        public string Verdict
        {
            get { return _verdict; }
            set
            {
                if (_verdict != value)
                {
                    _verdict = value;
                    OnPropertyChanged("Verdict");
                    OnPropertyChanged("VerdictBadgeText");
                }
            }
        }

        private string _verdictReason = "";
        public string VerdictReason
        {
            get { return _verdictReason; }
            set
            {
                if (_verdictReason != value)
                {
                    _verdictReason = value;
                    OnPropertyChanged("VerdictReason");
                }
            }
        }

        private Brush _verdictBg;
        public Brush VerdictBg
        {
            get { return _verdictBg; }
            set { _verdictBg = value; OnPropertyChanged("VerdictBg"); }
        }

        private Brush _verdictFg;
        public Brush VerdictFg
        {
            get { return _verdictFg; }
            set { _verdictFg = value; OnPropertyChanged("VerdictFg"); }
        }

        public string VerdictBadgeText
        {
            get
            {
                if (_verdict == "THREAT") return "✖ THREAT";
                if (_verdict == "SUSPICIOUS") return "⚠ SUSPICIOUS";
                if (_verdict == "TRUSTED") return "✓ TRUSTED";
                return "✓ GOOD";
            }
        }

        private bool _showVerdictPill = true;
        public bool ShowVerdictPill
        {
            get { return _showVerdictPill; }
            set
            {
                if (_showVerdictPill != value)
                {
                    _showVerdictPill = value;
                    OnPropertyChanged("ShowVerdictPill");
                    OnPropertyChanged("VerdictPillVisibility");
                }
            }
        }

        public Visibility VerdictPillVisibility
        {
            get { return _showVerdictPill ? Visibility.Visible : Visibility.Collapsed; }
        }

        private bool _isCompact = false;
        public bool IsCompact
        {
            get { return _isCompact; }
            set
            {
                if (_isCompact != value)
                {
                    _isCompact = value;
                    OnPropertyChanged("IsCompact");
                    OnPropertyChanged("DetailsVisibility");
                    OnPropertyChanged("CardInnerPadding");
                }
            }
        }

        public Visibility DetailsVisibility
        {
            get { return _isCompact ? Visibility.Collapsed : Visibility.Visible; }
        }

        public Thickness CardInnerPadding
        {
            get { return _isCompact ? new Thickness(0) : new Thickness(0, 2, 0, 2); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class HiddenProcessItem : INotifyPropertyChanged
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; }
        public string ParentName { get; set; }
        public string ServiceLabel { get; set; }
        public string Role { get; set; }
        public string Publisher { get; set; }
        public bool IsSigned { get; set; }
        public bool IsMicrosoft { get; set; }
        public double MemoryMb { get; set; }
        public int ConnCount { get; set; }
        public string RawEndpoints { get; set; }
        public string ProcessPath { get; set; }
        public string CommandLine { get; set; }

        private bool _maskIp = true;
        public bool MaskIp
        {
            get { return _maskIp; }
            set
            {
                if (_maskIp != value)
                {
                    _maskIp = value;
                    OnPropertyChanged("Endpoints");
                    OnPropertyChanged("SummaryLine");
                }
            }
        }

        public string Endpoints
        {
            get { return IpPrivacyHelper.ApplyIpMask(RawEndpoints, _maskIp); }
        }

        public string ServiceOrRole
        {
            get
            {
                if (!string.IsNullOrEmpty(ServiceLabel))
                    return "Hosting Windows Service(s): " + ServiceLabel;
                return Role;
            }
        }

        public string SummaryLine
        {
            get
            {
                string netPart = ConnCount > 0
                    ? string.Format("  |  {0} external connection(s): {1}", ConnCount, Endpoints)
                    : "  |  No external connections";
                return string.Format("PID {0}  •  Parent: {1}  •  {2:0.0} MB RAM{3}", Pid, ParentName, MemoryMb, netPart);
            }
        }

        public string TrustText
        {
            get { return IsSigned ? ("✓ " + Publisher) : ("⚠ " + Publisher); }
        }

        public Brush TrustBg { get; set; }
        public Brush TrustFg { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class NetworkConnectionItem : INotifyPropertyChanged
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; }
        public string ServiceLabel { get; set; }
        public string RawLocalEndpoint { get; set; }
        public string RawRemoteEndpoint { get; set; }
        public string RemoteIp { get; set; }
        public int RemotePort { get; set; }
        public string State { get; set; }
        public string PortMeaning { get; set; }
        public bool IsHidden { get; set; }
        public string Publisher { get; set; }
        public bool IsSigned { get; set; }
        public string ProcessPath { get; set; }

        private string _resolvedHost;
        public string ResolvedHost
        {
            get { return _resolvedHost; }
            set
            {
                if (_resolvedHost != value)
                {
                    _resolvedHost = value;
                    OnPropertyChanged("ResolvedHost");
                    OnPropertyChanged("EndpointLine");
                }
            }
        }

        private bool _maskIp = true;
        public bool MaskIp
        {
            get { return _maskIp; }
            set
            {
                if (_maskIp != value)
                {
                    _maskIp = value;
                    OnPropertyChanged("EndpointLine");
                }
            }
        }

        public string VisibilityTag { get { return IsHidden ? "HIDDEN BG" : "VISIBLE APP"; } }
        public Brush VisibilityBg { get; set; }
        public Brush VisibilityFg { get; set; }

        public string DisplayProcess
        {
            get
            {
                if (!string.IsNullOrEmpty(ServiceLabel))
                    return string.Format("{0}  [{1}]", ProcessName, ServiceLabel);
                return ProcessName;
            }
        }

        public string EndpointLine
        {
            get
            {
                string rem = IpPrivacyHelper.ApplyIpMask(RawRemoteEndpoint, _maskIp);
                string host = IpPrivacyHelper.ApplyIpMask(_resolvedHost, _maskIp);
                string hostPart = !string.IsNullOrEmpty(host) ? string.Format("  ({0})", host) : "";
                return string.Format("Remote: {0}{1}  •  {2}", rem, hostPart, PortMeaning);
            }
        }

        public string TrustMeta
        {
            get { return string.Format("PID {0}  •  {1}  •  State: {2}", Pid, IsSigned ? ("✓ " + Publisher) : ("⚠ " + Publisher), State); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class ListeningPortItem : INotifyPropertyChanged
    {
        public int Pid { get; set; }
        public string ProcessName { get; set; }
        public string ServiceLabel { get; set; }
        public string RawLocalAddress { get; set; }
        public int LocalPort { get; set; }
        public string PortMeaning { get; set; }
        public bool IsHidden { get; set; }
        public string Publisher { get; set; }
        public bool IsSigned { get; set; }
        public string ProcessPath { get; set; }

        private bool _maskIp = true;
        public bool MaskIp
        {
            get { return _maskIp; }
            set
            {
                if (_maskIp != value)
                {
                    _maskIp = value;
                    OnPropertyChanged("BindLine");
                }
            }
        }

        public string DisplayProcess
        {
            get
            {
                if (!string.IsNullOrEmpty(ServiceLabel))
                    return string.Format("{0}  [{1}]", ProcessName, ServiceLabel);
                return ProcessName;
            }
        }

        public string BindLine
        {
            get
            {
                string addr = RawLocalAddress;
                if (_maskIp && addr != "0.0.0.0" && addr != "127.0.0.1" && addr != "::" && addr != "::1")
                    addr = IpPrivacyHelper.ApplyIpMask(addr, true);
                return string.Format("Listening on {0}:{1}  •  {2}", addr, LocalPort, PortMeaning);
            }
        }

        public string TrustMeta
        {
            get { return string.Format("PID {0}  •  {1}  •  {2}", Pid, IsHidden ? "Background Process" : "Visible App", IsSigned ? ("✓ " + Publisher) : ("⚠ " + Publisher)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null) handler(this, new PropertyChangedEventArgs(name));
        }
    }

    public class PrivacyAccessItem
    {
        public string Capability { get; set; }
        public string AppName { get; set; }
        public string AppPath { get; set; }
        public bool IsActive { get; set; }
        public string StartTime { get; set; }
        public string StopTime { get; set; }
        public string Duration { get; set; }

        public string StatusBadge { get { return IsActive ? "● ACTIVE NOW" : Capability.ToUpperInvariant(); } }
        public string DetailsLine { get { return string.Format("Last Used: {0}  •  Duration: {1}  •  {2}", StartTime, Duration, AppPath); } }
        public Brush BadgeBg { get; set; }
        public Brush BadgeFg { get; set; }
    }

    public class StartupTaskItem
    {
        public string Kind { get; set; }
        public string Name { get; set; }
        public string Command { get; set; }
        public string Publisher { get; set; }
        public bool IsSigned { get; set; }
        public string State { get; set; }
        public string Description { get; set; }

        public string MetaLine { get { return string.Format("{0}  •  {1}  •  {2}", Kind, State, IsSigned ? ("✓ " + Publisher) : ("⚠ " + Publisher)); } }
        public Brush KindBg { get; set; }
        public Brush KindFg { get; set; }
    }
}
