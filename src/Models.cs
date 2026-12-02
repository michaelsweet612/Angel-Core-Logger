using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public class AppSettings
    {
        public bool MaskIp { get; set; }
        public bool DeepHiddenMode { get; set; }
        public bool StartMinimizedToTray { get; set; }
        public bool MinimizeToTrayOnClose { get; set; }
        public bool AlwaysOnTop { get; set; }
        public bool AutoCheckUpdates { get; set; }
        public int PollIntervalMs { get; set; }
        public int MaxEventsInMemory { get; set; }

        // Granular computer logging module toggles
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

        // Alternate / schedule & security alert settings
        public int BatteryIntervalMinutes { get; set; }
        public bool AutoPauseResumeEnabled { get; set; }
        public int AutoRunMinutes { get; set; }
        public int AutoPauseMinutes { get; set; }
        public bool EnableSecurityNotifications { get; set; }

        // Persistent per-app verdicts remembered across relaunches: "SAFE", "SUSPICIOUS", "THREAT"
        public Dictionary<string, string> ProcessVerdicts { get; set; }

        public List<string> ExcludedProcesses { get; set; }

        public AppSettings()
        {
            ApplyDefaults();
        }

        public void ApplyDefaults()
        {
            MaskIp = true;
            DeepHiddenMode = true;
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

            BatteryIntervalMinutes = 5;
            AutoPauseResumeEnabled = false;
            AutoRunMinutes = 10;
            AutoPauseMinutes = 2;
            EnableSecurityNotifications = true;
            ProcessVerdicts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            ExcludedProcesses = new List<string> { "AngelSystemLoggerPro", "Start-LocalLogger" };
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

        public static AppSettings Load()
        {
            string path = GetSettingsPath();
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    AppSettings loaded = ser.Deserialize<AppSettings>(json);
                    if (loaded != null)
                    {
                        // Backward-compatible upgrade for older settings.json files missing new fields
                        Dictionary<string, object> rawDict = ser.Deserialize<Dictionary<string, object>>(json);
                        if (rawDict != null)
                        {
                            if (!rawDict.ContainsKey("AutoCheckUpdates")) loaded.AutoCheckUpdates = true;
                            if (!rawDict.ContainsKey("PollIntervalMs") || loaded.PollIntervalMs < 250) loaded.PollIntervalMs = 900;
                            if (!rawDict.ContainsKey("MaxEventsInMemory") || loaded.MaxEventsInMemory < 100) loaded.MaxEventsInMemory = 800;
                            if (!rawDict.ContainsKey("LogHiddenProcesses")) loaded.LogHiddenProcesses = true;
                            if (!rawDict.ContainsKey("LogAppsAndWindows")) loaded.LogAppsAndWindows = true;
                            if (!rawDict.ContainsKey("LogNetworkConnections")) loaded.LogNetworkConnections = true;
                            if (!rawDict.ContainsKey("LogListeningPorts")) loaded.LogListeningPorts = true;
                            if (!rawDict.ContainsKey("LogDnsLookups")) loaded.LogDnsLookups = true;
                            if (!rawDict.ContainsKey("LogHardwarePrivacy")) loaded.LogHardwarePrivacy = true;
                            if (!rawDict.ContainsKey("LogScheduledTasks")) loaded.LogScheduledTasks = true;
                            if (!rawDict.ContainsKey("LogWindowsServices")) loaded.LogWindowsServices = true;
                            if (!rawDict.ContainsKey("LogFileDrops")) loaded.LogFileDrops = true;
                            if (!rawDict.ContainsKey("LogStartupChanges")) loaded.LogStartupChanges = true;
                            if (!rawDict.ContainsKey("LogBatteryStatus")) loaded.LogBatteryStatus = true;
                            if (!rawDict.ContainsKey("LogNotifications")) loaded.LogNotifications = true;
                            if (!rawDict.ContainsKey("LogUsbDevices")) loaded.LogUsbDevices = true;
                            if (!rawDict.ContainsKey("LogAudioBluetooth")) loaded.LogAudioBluetooth = true;
                            if (!rawDict.ContainsKey("LogWifiNetwork")) loaded.LogWifiNetwork = true;
                            if (!rawDict.ContainsKey("LogClipboardActivity")) loaded.LogClipboardActivity = true;
                            if (!rawDict.ContainsKey("LogUserFileActivity")) loaded.LogUserFileActivity = true;
                            if (!rawDict.ContainsKey("LogInstalledApps")) loaded.LogInstalledApps = true;
                            if (!rawDict.ContainsKey("LogWindowsUpdates")) loaded.LogWindowsUpdates = true;
                            if (!rawDict.ContainsKey("LogDisplaySession")) loaded.LogDisplaySession = true;
                            if (!rawDict.ContainsKey("BatteryIntervalMinutes") || loaded.BatteryIntervalMinutes < 1) loaded.BatteryIntervalMinutes = 5;
                            if (!rawDict.ContainsKey("AutoRunMinutes") || loaded.AutoRunMinutes < 1) loaded.AutoRunMinutes = 10;
                            if (!rawDict.ContainsKey("AutoPauseMinutes") || loaded.AutoPauseMinutes < 1) loaded.AutoPauseMinutes = 2;
                            if (!rawDict.ContainsKey("EnableSecurityNotifications")) loaded.EnableSecurityNotifications = true;
                        }
                        if (loaded.ProcessVerdicts == null)
                            loaded.ProcessVerdicts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        else
                            loaded.ProcessVerdicts = new Dictionary<string, string>(loaded.ProcessVerdicts, StringComparer.OrdinalIgnoreCase);

                        if (loaded.ExcludedProcesses == null)
                            loaded.ExcludedProcesses = new List<string>();
                        if (!loaded.ExcludedProcesses.Exists(p => p.Equals("AngelSystemLoggerPro", StringComparison.OrdinalIgnoreCase)))
                            loaded.ExcludedProcesses.Insert(0, "AngelSystemLoggerPro");
                        if (!loaded.ExcludedProcesses.Exists(p => p.Equals("Start-LocalLogger", StringComparison.OrdinalIgnoreCase)))
                            loaded.ExcludedProcesses.Insert(1, "Start-LocalLogger");
                        return loaded;
                    }
                }
            }
            catch { }
            AppSettings defaults = new AppSettings();
            defaults.Save();
            return defaults;
        }

        public void Save()
        {
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(this);
                File.WriteAllText(GetSettingsPath(), json);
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
                if (!string.IsNullOrEmpty(_resolvedHost) &&
                    sub.IndexOf(_resolvedHost, StringComparison.OrdinalIgnoreCase) < 0 &&
                    (RawTitle ?? "").IndexOf(_resolvedHost, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return string.Format("{0} • Endpoint: {1}", sub, _resolvedHost);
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
                string ipText = IpPrivacyHelper.ApplyIpMask(RemoteIp, _maskIp);
                if (RemotePort > 0) ipText = string.Format("{0}:{1}", ipText, RemotePort);
                if (!string.IsNullOrEmpty(_resolvedHost))
                    return string.Format("{0} ({1})", ipText, _resolvedHost);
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
                string hostPart = !string.IsNullOrEmpty(_resolvedHost) ? string.Format("  ({0})", _resolvedHost) : "";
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
