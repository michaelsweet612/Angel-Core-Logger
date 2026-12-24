using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ellipse = System.Windows.Shapes.Ellipse;
using WinForms = System.Windows.Forms;

namespace AngelSystemLoggerPro
{
    public class MainWindow : Window
    {
        private readonly string _exePath;
        private readonly string _exeDir;
        private readonly AppSettings _settings;
        private Process _psEngineProcess;
        private ChildProcessJob _psJobObject;
        private WinForms.NotifyIcon _trayIcon;
        private WinForms.ToolStripMenuItem _trayPauseMenu;
        private bool _forceExit = false;
        private bool _shownTrayTip = false;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // Collections & Views
        private readonly ObservableCollection<ActivityEventItem> _allEvents = new ObservableCollection<ActivityEventItem>();
        private readonly ObservableCollection<ActivityEventItem> _securityAlerts = new ObservableCollection<ActivityEventItem>();
        private readonly ObservableCollection<HiddenProcessItem> _hiddenProcesses = new ObservableCollection<HiddenProcessItem>();
        private readonly ObservableCollection<NetworkConnectionItem> _connections = new ObservableCollection<NetworkConnectionItem>();
        private readonly ObservableCollection<ListeningPortItem> _listeningPorts = new ObservableCollection<ListeningPortItem>();
        private readonly ObservableCollection<PrivacyAccessItem> _privacyItems = new ObservableCollection<PrivacyAccessItem>();
        private readonly ObservableCollection<StartupTaskItem> _startupItems = new ObservableCollection<StartupTaskItem>();
        private readonly ObservableCollection<StartupTaskItem> _runningTasks = new ObservableCollection<StartupTaskItem>();
        private readonly ObservableCollection<StartupTaskItem> _fileDrops = new ObservableCollection<StartupTaskItem>();

        private ICollectionView _eventsView;
        private ICollectionView _securityView;
        private ICollectionView _hiddenView;
        private ICollectionView _connectionsView;
        private ICollectionView _listeningView;
        private ICollectionView _privacyView;
        private ICollectionView _startupView;
        private ICollectionView _tasksView;
        private ICollectionView _dropsView;

        // State
        private bool _isPaused = false;
        private bool _lowBatteryAutoPaused = false;
        private DispatcherTimer _autoCycleTimer;
        private DispatcherTimer _autoClearTimer;
        private readonly Dictionary<string, DateTime> _lastSecurityAlertByProc = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private string _activeMainTab = "ACTIVITY"; // ACTIVITY, SECURITY, HIDDEN, NETWORK, STARTUP
        private string _activeNetSubTab = "CONNS";  // CONNS, LISTEN, PRIVACY
        private string _activeStartSubTab = "STARTUP"; // STARTUP, TASKS, DROPS
        private string _selectedCategory = "ALL";
        private string _searchQuery = "";
        private bool _onlyHiddenWithNet = false;
        private bool _hideMicrosoftHidden = false;
        private bool _showReviewedSecurity = false;
        private int _totalHiddenProcessCount = 0;

        private int _cntAll = 0;
        private int _cntHidden = 0;
        private int _cntNetworkDns = 0;
        private int _cntAppWin = 0;
        private int _cntPrivacySys = 0;

        // Bound UI Controls
        private TextBlock _engineStatusText;
        private Ellipse _engineStatusDot;
        private TextBlock _vitalsText;
        private Border _vitalsBadgeBorder;
        private TextBlock _versionBadgeText;
        private ColumnDefinition _schematicColumn;
        private Canvas _telemetrySchematicCanvas;
        private Button _deepScanBtn;
        private TextBlock _cycleStatusText;
        private Border _privBadge;
        private TextBlock _privBadgeText;

        private Button _navActivityBtn, _navSecurityBtn;
        private Grid _viewActivity, _viewSecurity, _viewHidden, _viewNetwork, _viewStartup;

        // Contextual sub-bar inside the 5 filter cards (replaces old top tabs)
        private Border _categorySubBar;
        private Button _catSubFeedBtn, _catSubHiddenProcsBtn, _catSubOutBtn, _catSubListenBtn;
        private Button _catSubPrivacyBtn, _catSubStartupBtn, _catSubTasksBtn, _catSubDropsBtn;
        private string _activeSubMode = "FEED";

        private Border _statAllCard, _statHiddenCard, _statNetCard, _statAppCard, _statPrivCard;
        private TextBlock _statAllText, _statHiddenText, _statNetText, _statAppText, _statPrivText;

        private TextBox _searchBox;
        private TextBlock _searchWatermark;
        private Button _searchClearBtn;

        private Border _emptyStatePanel;
        private ListBox _eventsListBox;

        // Security Alerts tab controls
        private TextBlock _securitySummaryText;
        private CheckBox _securityShowReviewedCheck;
        private Border _securityEmptyPanel;
        private ListBox _securityListBox;
        private TextBlock _securityInspectorText;
        private ActivityEventItem _selectedSecurityAlert;

        // Hidden Background tab controls
        private TextBlock _hiddenSummaryText;
        private CheckBox _hiddenOnlyNetCheck;
        private CheckBox _hiddenNoMsCheck;
        private ListBox _hiddenListBox;
        private TextBlock _hiddenInspectorText;
        private HiddenProcessItem _selectedHidden;

        // Network & Privacy tab controls
        private Button _subConnsBtn, _subListenBtn, _subPrivacyBtn;
        private ListBox _connsListBox, _listenListBox, _privacyListBox;
        private TextBlock _micBannerText, _camBannerText, _locBannerText;

        // Startup & Tasks tab controls
        private Button _subStartupBtn, _subTasksBtn, _subDropsBtn;
        private ListBox _startupListBox, _tasksListBox, _dropsListBox;

        // Footer controls
        private TextBlock _diskFreeText;
        private Button _settingsBtn;
        private ToggleButton _ipMaskToggle;
        private ToggleButton _deepBgToggle;
        private ToggleButton _startupToggle;
        private Button _liveModeBtn;
        private Button _pauseModeBtn;

        public MainWindow(string exePath, AppSettings settings, bool startMinimized, string previewOutPath)
        {
            _exePath = exePath;
            _exeDir = Path.GetDirectoryName(exePath) ?? AppDomain.CurrentDomain.BaseDirectory;
            _settings = settings;

            this.Title = "Angel Core Logger v" + UpdateService.CurrentVersion;
            Rect workArea = SystemParameters.WorkArea;
            double targetW = Math.Min(1180, Math.Max(780, workArea.Width - 60));
            double targetH = Math.Min(644, Math.Max(480, workArea.Height - 28));
            double targetL = workArea.Left + Math.Max(0, (workArea.Width - targetW) / 2.0);
            double targetT = workArea.Top + Math.Max(0, (workArea.Height - targetH) / 2.0);
            if (_settings.RememberWindowBounds && _settings.WindowWidth >= 640 && _settings.WindowHeight >= 400)
            {
                targetW = Math.Min(workArea.Width, Math.Max(640, _settings.WindowWidth));
                targetH = Math.Min(workArea.Height, Math.Max(400, _settings.WindowHeight));
                if (_settings.WindowLeft >= workArea.Left - 100 && _settings.WindowLeft <= workArea.Right - 100)
                    targetL = _settings.WindowLeft;
                if (_settings.WindowTop >= workArea.Top - 40 && _settings.WindowTop <= workArea.Bottom - 80)
                    targetT = _settings.WindowTop;
            }
            this.Width = targetW;
            this.Height = targetH;
            this.MinWidth = Math.Min(880, Math.Max(640, workArea.Width - 80));
            this.MinHeight = Math.Min(480, Math.Max(400, workArea.Height - 60));
            this.WindowStartupLocation = WindowStartupLocation.Manual;
            this.Left = targetL;
            this.Top = targetT;
            this.WindowStyle = WindowStyle.SingleBorderWindow;
            this.ResizeMode = ResizeMode.CanResize;
            this.Background = ProcessActionHelper.MakeFrozenBrush("#18181B");
            this.FontFamily = new FontFamily("Segoe UI");
            this.Topmost = _settings.AlwaysOnTop;

            InitializeWindowLayout();
            SetupCollectionViews();
            SetupTrayIcon();
            ApplyDisplayAndScheduleSettings();
            if (_settings.StartPaused) SetPauseState(true);
            UpdateDiskSpaceInfo();
            UpdateVitalsDisplay();
            StartPowerShellEngine();

            DispatcherTimer vitalsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            vitalsTimer.Tick += (s, e) => UpdateVitalsDisplay();
            vitalsTimer.Start();

            DispatcherTimer diskTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
            diskTimer.Tick += (s, e) => UpdateDiskSpaceInfo();
            diskTimer.Start();

            ConfigureAutoPauseResumeTimer();

            this.Closing += MainWindow_Closing;
            this.Closed += (s, e) => CleanupAndExit();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => StopPowerShellEngine();
            if (Application.Current != null)
            {
                Application.Current.Exit += (s, e) => StopPowerShellEngine();
            }

            if (startMinimized)
            {
                this.ShowInTaskbar = false;
                this.WindowState = WindowState.Minimized;
                this.Hide();
            }

            if (string.IsNullOrEmpty(previewOutPath) && _settings.AutoCheckUpdates)
            {
                DispatcherTimer updateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
                updateTimer.Tick += (s, e) =>
                {
                    updateTimer.Stop();
                    CheckForUpdates(false);
                };
                updateTimer.Start();
            }

            if (!string.IsNullOrEmpty(previewOutPath))
            {
                DispatcherTimer snapTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(9500) };
                snapTimer.Tick += (s, e) =>
                {
                    snapTimer.Stop();
                    try
                    {
                        string previewTab = (Environment.GetEnvironmentVariable("ANGEL_PREVIEW_TAB") ?? "").ToUpperInvariant();
                        if (previewTab == "HIDDEN")
                        {
                            SwitchMainTab("HIDDEN");
                            if (_hiddenListBox.Items.Count > 0 && _hiddenListBox.SelectedIndex < 0)
                                _hiddenListBox.SelectedIndex = 0;
                        }
                        else if (previewTab.StartsWith("NETWORK"))
                        {
                            SwitchMainTab("NETWORK");
                            if (previewTab.EndsWith("LISTEN")) SwitchNetSubTab("LISTEN");
                            else if (previewTab.EndsWith("PRIVACY")) SwitchNetSubTab("PRIVACY");
                            else SwitchNetSubTab("CONNS");
                        }
                        else if (previewTab.StartsWith("STARTUP"))
                        {
                            SwitchMainTab("STARTUP");
                            if (previewTab.EndsWith("TASKS")) SwitchStartSubTab("TASKS");
                            else if (previewTab.EndsWith("DROPS")) SwitchStartSubTab("DROPS");
                            else SwitchStartSubTab("STARTUP");
                        }
                        else
                        {
                            SwitchMainTab("ACTIVITY");
                        }

                        FrameworkElement content = this.Content as FrameworkElement;
                        if (content != null && content.ActualWidth > 0 && content.ActualHeight > 0)
                        {
                            content.InvalidateMeasure();
                            content.UpdateLayout();
                            Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Render);

                            RenderTargetBitmap rtb = new RenderTargetBitmap(
                                (int)content.ActualWidth, (int)content.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                            rtb.Render(content);
                            PngBitmapEncoder enc = new PngBitmapEncoder();
                            enc.Frames.Add(BitmapFrame.Create(rtb));
                            using (FileStream fs = new FileStream(previewOutPath, FileMode.Create, FileAccess.Write))
                            {
                                enc.Save(fs);
                            }
                        }
                    }
                    catch { }
                    _forceExit = true;
                    this.Close();
                };
                snapTimer.Start();
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ApplyDarkNativeWindowFrame();
        }

        private void ApplyDarkNativeWindowFrame()
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;

                int dark = 1;
                DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int)); // Win10 fallback

                int captionColor = 0x00241F1F; // #1F1F24 in COLORREF (0x00BBGGRR)
                DwmSetWindowAttribute(hwnd, 35, ref captionColor, sizeof(int)); // DWMWA_CAPTION_COLOR (Win11)

                int textColor = 0x00F5F4F4; // #F4F4F5
                DwmSetWindowAttribute(hwnd, 36, ref textColor, sizeof(int)); // DWMWA_TEXT_COLOR (Win11)

                int borderColor = 0x00443838; // #383844
                DwmSetWindowAttribute(hwnd, 34, ref borderColor, sizeof(int)); // DWMWA_BORDER_COLOR (Win11)
            }
            catch { }
        }

        public void BringToForeground()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                this.Show();
                this.ShowInTaskbar = true;
                if (this.WindowState == WindowState.Minimized)
                    this.WindowState = WindowState.Normal;
                this.Activate();
                this.Topmost = true;
                this.Topmost = false;
                this.Focus();
            }));
        }

        private void SetupTrayIcon()
        {
            try
            {
                System.Drawing.Icon trayIco = null;
                string icoPath = Path.Combine(_exeDir, "AngelSystemLoggerPro.ico");
                if (File.Exists(icoPath))
                    trayIco = new System.Drawing.Icon(icoPath);
                else
                    trayIco = System.Drawing.Icon.ExtractAssociatedIcon(_exePath);

                WinForms.ContextMenuStrip menu = new WinForms.ContextMenuStrip();
                menu.Items.Add("Open Angel Core Logger", null, (s, e) => BringToForeground());
                menu.Items.Add("Run Deep X-Ray Scan", null, (s, e) => TriggerDeepScan());
                _trayPauseMenu = new WinForms.ToolStripMenuItem("Pause Monitoring", null, (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(() => SetPauseState(!_isPaused)));
                });
                menu.Items.Add(_trayPauseMenu);
                menu.Items.Add("Clear In-Memory Feed", null, (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(() => ClearLiveFeed()));
                });
                menu.Items.Add(new WinForms.ToolStripSeparator());
                menu.Items.Add("Exit Completely", null, (s, e) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _forceExit = true;
                        this.Close();
                    }));
                });

                _trayIcon = new WinForms.NotifyIcon
                {
                    Icon = trayIco,
                    Text = "Angel Core Logger (100% Local Monitoring)",
                    Visible = true,
                    ContextMenuStrip = menu
                };
                _trayIcon.DoubleClick += (s, e) => BringToForeground();
                _trayIcon.BalloonTipClicked += (s, e) =>
                {
                    BringToForeground();
                    Dispatcher.BeginInvoke(new Action(() => SwitchMainTab("SECURITY")));
                };
            }
            catch { }
        }

        private void SaveWindowBoundsIfEnabled()
        {
            if (!_settings.RememberWindowBounds) return;
            try
            {
                if (this.WindowState == WindowState.Normal && this.ActualWidth >= 640 && this.ActualHeight >= 400)
                {
                    _settings.WindowWidth = Math.Round(this.ActualWidth);
                    _settings.WindowHeight = Math.Round(this.ActualHeight);
                    _settings.WindowLeft = Math.Round(this.Left);
                    _settings.WindowTop = Math.Round(this.Top);
                    _settings.Save();
                }
            }
            catch { }
        }

        private void MainWindow_Closing(object sender, CancelEventArgs e)
        {
            SaveWindowBoundsIfEnabled();
            if (!_forceExit && _settings.MinimizeToTrayOnClose && _trayIcon != null)
            {
                e.Cancel = true;
                HideToTrayWithHint();
            }
        }

        private void HideToTrayWithHint()
        {
            this.Hide();
            this.ShowInTaskbar = false;
            if (_trayIcon != null && !_shownTrayTip)
            {
                _shownTrayTip = true;
                try
                {
                    _trayIcon.ShowBalloonTip(2200, "Angel Core Logger",
                        "Still monitoring locally in the System Tray. Double-click the icon to reopen or right-click to exit.",
                        WinForms.ToolTipIcon.Info);
                }
                catch { }
            }
        }

        private void CleanupAndExit()
        {
            SaveWindowBoundsIfEnabled();
            StopPowerShellEngine();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }

        private void InitializeWindowLayout()
        {
            string xaml = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Background='#18181B' BorderBrush='#27272E' BorderThickness='0,1,0,0'>

    <Border.Resources>
        <Style x:Key='PillSwitchStyle' TargetType='ToggleButton'>
            <Setter Property='Width' Value='40'/>
            <Setter Property='Height' Value='21'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='ToggleButton'>
                        <Border x:Name='Track' CornerRadius='10.5' Background='#32323A' BorderBrush='#454550' BorderThickness='1' Padding='2'>
                            <Ellipse x:Name='Thumb' Width='15' Height='15' Fill='#F4F4F6' HorizontalAlignment='Left'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='Track' Property='Background' Value='#34D399'/>
                                <Setter TargetName='Track' Property='BorderBrush' Value='#10B981'/>
                                <Setter TargetName='Thumb' Property='HorizontalAlignment' Value='Right'/>
                                <Setter TargetName='Thumb' Property='Fill' Value='#141417'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='GoldActionBtn' TargetType='Button'>
            <Setter Property='Background' Value='#D5A449'/>
            <Setter Property='Foreground' Value='#161618'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='13,6'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#E2B45B'/>
                            </Trigger>
                            <Trigger Property='IsPressed' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#C09038'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='DarkPillBtn' TargetType='Button'>
            <Setter Property='Background' Value='#26262D'/>
            <Setter Property='Foreground' Value='#E4E4E7'/>
            <Setter Property='BorderBrush' Value='#35353E'/>
            <Setter Property='FontSize' Value='12'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='11,6'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#303039'/>
                                <Setter TargetName='Bd' Property='BorderBrush' Value='#4A4A57'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='NavTabBtn' TargetType='Button'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#A1A1AA'/>
            <Setter Property='FontSize' Value='12'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='10,5.5'/>
            <Setter Property='Margin' Value='0,0,3,0'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#2A2A32'/>
                                <Setter Property='Foreground' Value='#F4F4F5'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key='CaptionBtn' TargetType='Button'>
            <Setter Property='Width' Value='38'/>
            <Setter Property='Height' Value='36'/>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#A1A1AA'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='BorderThickness' Value='0'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#2D2D36'/>
                                <Setter Property='Foreground' Value='#FFFFFF'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style TargetType='ScrollBar'>
            <Setter Property='Width' Value='8'/>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='ScrollBar'>
                        <Grid Background='#18181B' Width='8'>
                            <Track x:Name='PART_Track' IsDirectionReversed='True'>
                                <Track.Thumb>
                                    <Thumb>
                                        <Thumb.Template>
                                            <ControlTemplate TargetType='Thumb'>
                                                <Border CornerRadius='4' Background='#34343F' Margin='1,2'/>
                                            </ControlTemplate>
                                        </Thumb.Template>
                                    </Thumb>
                                </Track.Thumb>
                            </Track>
                        </Grid>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Border.Resources>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height='34'/>
            <RowDefinition Height='48'/>
            <RowDefinition Height='Auto'/>
            <RowDefinition Height='*'/>
            <RowDefinition Height='44'/>
        </Grid.RowDefinitions>

        <!-- 1. LIVE HARDWARE VITALS & PRIVACY STATUS STRIP -->
        <Border Grid.Row='0' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,0,0,1' Padding='14,0'>
            <Grid>
                <StackPanel Orientation='Horizontal' HorizontalAlignment='Left' VerticalAlignment='Center'>
                    <Ellipse Width='8' Height='8' Fill='#34D399' Margin='0,0,8,0'/>
                    <TextBlock Text='Real-Time Local System Telemetry' Foreground='#D4D4D8' FontSize='12' FontWeight='SemiBold' VerticalAlignment='Center'/>
                    <Border Background='#272730' BorderBrush='#383844' BorderThickness='1' CornerRadius='4' Padding='5,1' Margin='8,0,0,0' VerticalAlignment='Center'>
                        <TextBlock x:Name='VersionBadgeText' Text='v3.9.0' FontSize='10' FontWeight='Bold' Foreground='#D5A449'/>
                    </Border>
                    <Border x:Name='PrivBadge' Background='#22222A' BorderBrush='#33333E' BorderThickness='1' CornerRadius='4' Padding='6,1' Margin='6,0,0,0' VerticalAlignment='Center'>
                        <TextBlock x:Name='PrivBadgeText' Text='STANDARD MODE' FontSize='9.5' FontWeight='Bold' Foreground='#A1A1AA'/>
                    </Border>
                </StackPanel>

                <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                    <Border x:Name='VitalsBadgeBorder' Background='#151519' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='5' Padding='10,2.5' Margin='0,0,8,0' VerticalAlignment='Center'>
                        <TextBlock x:Name='VitalsText' Text='CPU 0%  •  RAM 0%  •  Mic: Idle  •  Cam: Idle' Foreground='#A1A1AA' FontSize='11' FontFamily='Consolas'/>
                    </Border>
                    <Button x:Name='SettingsBtn' Style='{StaticResource DarkPillBtn}' Content='⚙ Settings' FontSize='11' Padding='9,2.5' Margin='0,0,6,0' ToolTip='Open Global Settings, Logging Modules, Schedules &amp; Security Verdicts'/>
                    <Button x:Name='TrayBtn' Style='{StaticResource DarkPillBtn}' Content='▾ Send to Tray' FontSize='11' Padding='9,2.5' ToolTip='Hide window to System Tray while keeping monitoring active'/>
                </StackPanel>
            </Grid>
        </Border>

        <!-- 2. TOP NAVIGATION TABS (LIVE FEED & SECURITY ALERTS + RESERVED SPACE), SEARCH & ACTION BUTTONS -->
        <Border Grid.Row='1' Background='#1F1F24' BorderBrush='#2A2A32' BorderThickness='0,0,0,1' Padding='14,0'>
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width='Auto'/>
                    <ColumnDefinition Width='*'/>
                    <ColumnDefinition Width='Auto'/>
                </Grid.ColumnDefinitions>

                <!-- 2 Primary Navigation Tabs (clean open space reserved beside them for future sections) -->
                <StackPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                    <Button x:Name='NavActivityBtn' Style='{StaticResource NavTabBtn}' Padding='11,5.5' Background='#2E2E37' Foreground='#F4F4F5' Content='Live Feed (0)'/>
                    <Button x:Name='NavSecurityBtn' Style='{StaticResource NavTabBtn}' Padding='11,5.5' Content='Security Alerts (0)'/>
                </StackPanel>

                <!-- Search Input with Placeholder -->
                <Border Grid.Column='1' Margin='10,0' Height='32' MinWidth='150' MaxWidth='380' HorizontalAlignment='Stretch' CornerRadius='7' Background='#151519' BorderBrush='#2E2E37' BorderThickness='1' VerticalAlignment='Center'>
                    <Grid>
                        <TextBlock x:Name='SearchWatermark' Text='Search process, domain, PID, path...' Foreground='#52525B' FontSize='12'
                                   VerticalAlignment='Center' Margin='10,0,26,0' IsHitTestVisible='False'/>
                        <TextBox x:Name='SearchBox' Background='Transparent' Foreground='#F4F4F5' CaretBrush='#D5A449'
                                 BorderThickness='0' VerticalContentAlignment='Center' Padding='10,0,26,0' FontSize='12'/>
                        <Button x:Name='SearchClearBtn' Content='✕' Visibility='Collapsed' HorizontalAlignment='Right' VerticalAlignment='Center'
                                Margin='0,0,6,0' Background='Transparent' Foreground='#71717A' BorderThickness='0' FontSize='11' Cursor='Hand'/>
                    </Grid>
                </Border>

                <!-- Status Pill & Action Buttons -->
                <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Center'>
                    <Border CornerRadius='7' Background='#25252C' BorderBrush='#34343F' BorderThickness='1' Padding='9,5' Margin='0,0,7,0' VerticalAlignment='Center'
                            ToolTip='PowerShell deep telemetry collector status'>
                        <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                            <Ellipse x:Name='EngineStatusDot' Width='8' Height='8' Fill='#34D399' Margin='0,0,6,0' VerticalAlignment='Center'/>
                            <TextBlock x:Name='EngineStatusText' Text='Starting...' Foreground='#E4E4E7' FontSize='12' FontWeight='Medium' VerticalAlignment='Center'/>
                        </StackPanel>
                    </Border>

                    <Button x:Name='ExportPdfTopBtn' Style='{StaticResource DarkPillBtn}' Content='Export PDF' Margin='0,0,7,0' ToolTip='Save current dark-themed activity &amp; system snapshot as PDF'/>
                    <Button x:Name='DeepScanBtn' Style='{StaticResource GoldActionBtn}' Content='+ Deep Scan' ToolTip='Force immediate PowerShell Deep X-Ray scan of hidden processes, sockets, privacy &amp; tasks'/>
                </StackPanel>
            </Grid>
        </Border>

        <!-- 3. TELEMETRY SCHEMATIC & 5 CLICKABLE FILTER CARDS -->
        <Border Grid.Row='2' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,0,0,1' Padding='14,9'>
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition x:Name='SchematicColumn' Width='198'/>
                    <ColumnDefinition Width='*'/>
                </Grid.ColumnDefinitions>

                <Canvas x:Name='TelemetrySchematicCanvas' Grid.Column='0' Width='190' Height='50' VerticalAlignment='Center' HorizontalAlignment='Left'>
                    <TextBlock Text='BG SPAWNS' FontSize='8.5' FontFamily='Consolas' Foreground='#71717A' Canvas.Left='0' Canvas.Top='3'/>
                    <TextBlock Text='NET / DNS' FontSize='8.5' FontFamily='Consolas' Foreground='#71717A' Canvas.Left='0' Canvas.Top='19'/>
                    <TextBlock Text='MIC &amp; TASKS' FontSize='8.5' FontFamily='Consolas' Foreground='#71717A' Canvas.Left='0' Canvas.Top='35'/>

                    <Ellipse Width='6' Height='6' Fill='#D5A449' Canvas.Left='62' Canvas.Top='5'/>
                    <Ellipse Width='6' Height='6' Fill='#34D399' Canvas.Left='62' Canvas.Top='21'/>
                    <Ellipse Width='6' Height='6' Fill='#F87171' Canvas.Left='62' Canvas.Top='37'/>

                    <Path Stroke='#52525B' StrokeThickness='1.4' StrokeDashArray='3,2' Data='M 68,8 C 88,8 94,24 112,24'/>
                    <Path Stroke='#52525B' StrokeThickness='1.4' StrokeDashArray='3,2' Data='M 68,24 L 112,24'/>
                    <Path Stroke='#52525B' StrokeThickness='1.4' StrokeDashArray='3,2' Data='M 68,40 C 88,40 94,24 112,24'/>

                    <Ellipse Width='14' Height='14' Stroke='#71717A' StrokeThickness='1.2' StrokeDashArray='2,2' Canvas.Left='106' Canvas.Top='17'/>
                    <Path Stroke='#34D399' StrokeThickness='2.4' Data='M 114,24 L 154,24'/>
                    <Polygon Points='152,19 161,24 152,29' Fill='#34D399'/>
                    <TextBlock Text='PS ENGINE' FontSize='8.5' FontWeight='Bold' FontFamily='Consolas' Foreground='#A1A1AA' Canvas.Left='120' Canvas.Top='6'/>
                </Canvas>

                <UniformGrid Grid.Column='1' Columns='5' VerticalAlignment='Center'>
                    <Border x:Name='StatAllCard' Background='#23232A' BorderBrush='#D5A449' BorderThickness='1.5' CornerRadius='7' Padding='10,6' Margin='3,0' Cursor='Hand' ToolTip='Show all captured activity'>
                        <StackPanel>
                            <TextBlock Text='ALL EVENTS' FontSize='9.5' FontWeight='Bold' Foreground='#A1A1AA'/>
                            <TextBlock x:Name='StatAllText' Text='0' FontSize='17' FontWeight='Bold' Foreground='#F4F4F5'/>
                        </StackPanel>
                    </Border>
                    <Border x:Name='StatHiddenCard' Background='#222227' BorderBrush='#382E1E' BorderThickness='1' CornerRadius='7' Padding='10,6' Margin='3,0' Cursor='Hand' ToolTip='Filter: Hidden windowless spawns &amp; silent scripts'>
                        <StackPanel>
                            <TextBlock Text='HIDDEN BG' FontSize='9.5' FontWeight='Bold' Foreground='#D5A449'/>
                            <TextBlock x:Name='StatHiddenText' Text='0' FontSize='17' FontWeight='Bold' Foreground='#FBBF24'/>
                        </StackPanel>
                    </Border>
                    <Border x:Name='StatNetCard' Background='#222227' BorderBrush='#1E3A34' BorderThickness='1' CornerRadius='7' Padding='10,6' Margin='3,0' Cursor='Hand' ToolTip='Filter: External network sockets, listening ports, DNS lookups &amp; telemetry domains'>
                        <StackPanel>
                            <TextBlock Text='NETWORK &amp; DNS' FontSize='9.5' FontWeight='Bold' Foreground='#34D399'/>
                            <TextBlock x:Name='StatNetText' Text='0' FontSize='17' FontWeight='Bold' Foreground='#34D399'/>
                        </StackPanel>
                    </Border>
                    <Border x:Name='StatAppCard' Background='#222227' BorderBrush='#23354D' BorderThickness='1' CornerRadius='7' Padding='10,6' Margin='3,0' Cursor='Hand' ToolTip='Filter: Visible apps &amp; active window/tab changes'>
                        <StackPanel>
                            <TextBlock Text='APPS &amp; TABS' FontSize='9.5' FontWeight='Bold' Foreground='#60A5FA'/>
                            <TextBlock x:Name='StatAppText' Text='0' FontSize='17' FontWeight='Bold' Foreground='#60A5FA'/>
                        </StackPanel>
                    </Border>
                    <Border x:Name='StatPrivCard' Background='#222227' BorderBrush='#3D262A' BorderThickness='1' CornerRadius='7' Padding='10,6' Margin='3,0' Cursor='Hand' ToolTip='Filter: Mic/Webcam/Location, Startup, Tasks, Services &amp; File Drops'>
                        <StackPanel>
                            <TextBlock Text='PRIVACY &amp; SYS' FontSize='9.5' FontWeight='Bold' Foreground='#F87171'/>
                            <TextBlock x:Name='StatPrivText' Text='0' FontSize='17' FontWeight='Bold' Foreground='#F87171'/>
                        </StackPanel>
                    </Border>
                </UniformGrid>
            </Grid>
        </Border>

        <!-- 4. MAIN WORKSPACE (CONSOLIDATED UNDER THE 5 FILTER CARDS + SECURITY ALERTS) -->
        <Grid Grid.Row='3' Background='#18181B'>
            <Grid.RowDefinitions>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='*'/>
            </Grid.RowDefinitions>

            <!-- Contextual Sub-View Bar for HIDDEN BG, NETWORK & DNS, and PRIVACY & SYS cards -->
            <Border x:Name='CategorySubBar' Grid.Row='0' Visibility='Collapsed' Background='#1D1D23' BorderBrush='#2A2A33' BorderThickness='0,0,0,1' Padding='14,6'>
                <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                    <Button x:Name='CatSubFeedBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Content='Live Events'/>
                    <Button x:Name='CatSubHiddenProcsBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Active Hidden Processes (0)'/>
                    <Button x:Name='CatSubOutBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Outbound Connections (0)'/>
                    <Button x:Name='CatSubListenBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Listening Ports (0)'/>
                    <Button x:Name='CatSubPrivacyBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Mic / Cam / Loc (0)'/>
                    <Button x:Name='CatSubStartupBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Startup Apps (0)'/>
                    <Button x:Name='CatSubTasksBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Running Tasks (0)'/>
                    <Button x:Name='CatSubDropsBtn' Style='{StaticResource NavTabBtn}' Padding='10,4' Visibility='Collapsed' Content='Temp / Drops (0)'/>
                </StackPanel>
            </Border>

            <Grid Grid.Row='1'>
            <!-- VIEW 1: FULL-WIDTH LIVE ACTIVITY STREAM (CLICK ANY CARD TO OPEN POPUP EVENT INSPECTOR) -->
            <Grid x:Name='ViewActivity' Visibility='Visible'>
                <Border x:Name='EmptyStatePanel' Visibility='Visible' HorizontalAlignment='Center' VerticalAlignment='Center' Padding='24'>
                    <StackPanel HorizontalAlignment='Center'>
                        <TextBlock Text='Monitoring computer activity locally...' FontSize='16' FontWeight='SemiBold' Foreground='#F4F4F5' HorizontalAlignment='Center'/>
                        <TextBlock Text='New app launches, hidden background processes, network sockets, DNS lookups, Mic/Webcam access &amp; tasks appear here in real time. Click any card to inspect full X-Ray details.'
                                   FontSize='12.5' Foreground='#71717A' HorizontalAlignment='Center' TextWrapping='Wrap' TextAlignment='Center' MaxWidth='520' Margin='0,8,0,0'/>
                    </StackPanel>
                </Border>

                <ListBox x:Name='EventsListBox' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled'
                         VirtualizingStackPanel.IsVirtualizing='True'
                         VirtualizingStackPanel.VirtualizationMode='Recycling'
                         Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                            <Setter Property='Template'>
                                <Setter.Value>
                                    <ControlTemplate TargetType='ListBoxItem'>
                                        <Border x:Name='CardBd' CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9' Cursor='Hand'
                                                ToolTip='Click to open Event Inspector popup'>
                                            <ContentPresenter/>
                                        </Border>
                                        <ControlTemplate.Triggers>
                                            <Trigger Property='IsMouseOver' Value='True'>
                                                <Setter TargetName='CardBd' Property='Background' Value='#25252C'/>
                                                <Setter TargetName='CardBd' Property='BorderBrush' Value='#D5A449'/>
                                            </Trigger>
                                            <Trigger Property='IsSelected' Value='True'>
                                                <Setter TargetName='CardBd' Property='Background' Value='#262630'/>
                                                <Setter TargetName='CardBd' Property='BorderBrush' Value='#D5A449'/>
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </Setter.Value>
                            </Setter>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='136'/>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='104'/>
                                </Grid.ColumnDefinitions>

                                <StackPanel Grid.Column='0' VerticalAlignment='Top'>
                                    <Border Background='{Binding BadgeBackground}' CornerRadius='5' Padding='7,3.5' HorizontalAlignment='Left'>
                                        <StackPanel Orientation='Horizontal'>
                                            <Ellipse Width='6' Height='6' Fill='{Binding DotBrush}' Margin='0,0,5,0' VerticalAlignment='Center'/>
                                            <TextBlock Text='{Binding Badge}' Foreground='{Binding BadgeForeground}' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                        </StackPanel>
                                    </Border>
                                    <TextBlock Text='{Binding TrustText}' Foreground='{Binding TrustBrush}' FontSize='10' Margin='1,4,0,0' TextTrimming='CharacterEllipsis'/>
                                </StackPanel>

                                <StackPanel Grid.Column='1' Margin='8,0,12,0'>
                                    <TextBlock Text='{Binding Title}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold' TextWrapping='Wrap'/>
                                    <TextBlock Text='{Binding Subtitle}' Foreground='#A1A1AA' FontSize='11.5' Margin='0,2.5,0,0' TextWrapping='Wrap'/>
                                    <TextBlock Text='{Binding Details}' Visibility='{Binding DetailsVisibility}' Foreground='#71717A' FontSize='10.5' FontFamily='Consolas' Margin='0,3,0,0' TextWrapping='Wrap'/>
                                </StackPanel>

                                <StackPanel Grid.Column='2' HorizontalAlignment='Right' VerticalAlignment='Top'>
                                    <TextBlock Text='{Binding Time}' Foreground='#71717A' FontSize='11' FontFamily='Consolas' HorizontalAlignment='Right'/>
                                    <Border Background='{Binding VerdictBg}' Visibility='{Binding VerdictPillVisibility}' CornerRadius='4' Padding='6,2' HorizontalAlignment='Right' Margin='0,5,0,0'>
                                        <TextBlock Text='{Binding VerdictBadgeText}' Foreground='{Binding VerdictFg}' FontSize='9.5' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                </StackPanel>
                            </Grid>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>
            </Grid>

            <!-- VIEW 1B: SECURITY ALERTS & SUSPICIOUS ACTIVITY MANAGER (MONITOR-ONLY) -->
            <Grid x:Name='ViewSecurity' Visibility='Collapsed'>
                <Grid.RowDefinitions>
                    <RowDefinition Height='46'/>
                    <RowDefinition Height='*'/>
                    <RowDefinition Height='50'/>
                </Grid.RowDefinitions>

                <Border Grid.Row='0' Background='#221C18' BorderBrush='#3D2C1E' BorderThickness='0,0,0,1' Padding='14,0'>
                    <Grid>
                        <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                            <Ellipse Width='8' Height='8' Fill='#FBBF24' Margin='0,0,8,0'/>
                            <TextBlock x:Name='SecuritySummaryText' Text='Monitor-Only Alerts: Angel Core Logger notifies you of suspicious activity without taking automatic action.'
                                       Foreground='#F4F4F5' FontSize='12' FontWeight='Medium' VerticalAlignment='Center'/>
                        </StackPanel>
                        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                            <CheckBox x:Name='SecurityShowReviewedCheck' Content='Show Safe / Reviewed' Foreground='#A1A1AA' FontSize='12' Margin='0,0,12,0' VerticalAlignment='Center'/>
                            <Button x:Name='SecurityClearSafeBtn' Style='{StaticResource DarkPillBtn}' Content='Clear Safe' Padding='10,4' FontSize='11.5'/>
                        </StackPanel>
                    </Grid>
                </Border>

                <Grid Grid.Row='1'>
                    <Border x:Name='SecurityEmptyPanel' Visibility='Visible' HorizontalAlignment='Center' VerticalAlignment='Center' Padding='24'>
                        <StackPanel HorizontalAlignment='Center'>
                            <TextBlock Text='No Active Security Alerts' FontSize='16' FontWeight='SemiBold' Foreground='#34D399' HorizontalAlignment='Center'/>
                            <TextBlock Text='Suspicious background scripts, unsigned hidden processes, startup persistence additions, and threats will appear here so you can inspect and decide.'
                                       FontSize='12.5' Foreground='#71717A' HorizontalAlignment='Center' TextWrapping='Wrap' TextAlignment='Center' MaxWidth='500' Margin='0,8,0,0'/>
                        </StackPanel>
                    </Border>

                    <ListBox x:Name='SecurityListBox' Background='Transparent' BorderThickness='0'
                             ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                        <ListBox.ItemContainerStyle>
                            <Style TargetType='ListBoxItem'>
                                <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                                <Setter Property='Padding' Value='0'/>
                                <Setter Property='Margin' Value='0,0,0,6'/>
                                <Setter Property='Background' Value='Transparent'/>
                                <Setter Property='Template'>
                                    <Setter.Value>
                                        <ControlTemplate TargetType='ListBoxItem'>
                                            <Border x:Name='SecBd' CornerRadius='8' Background='#221E22' BorderBrush='#3D2B24' BorderThickness='1' Padding='12,9' Cursor='Hand'>
                                                <ContentPresenter/>
                                            </Border>
                                            <ControlTemplate.Triggers>
                                                <Trigger Property='IsMouseOver' Value='True'>
                                                    <Setter TargetName='SecBd' Property='Background' Value='#282226'/>
                                                    <Setter TargetName='SecBd' Property='BorderBrush' Value='#FBBF24'/>
                                                </Trigger>
                                                <Trigger Property='IsSelected' Value='True'>
                                                    <Setter TargetName='SecBd' Property='Background' Value='#2B2326'/>
                                                    <Setter TargetName='SecBd' Property='BorderBrush' Value='#D5A449'/>
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Setter.Value>
                                </Setter>
                            </Style>
                        </ListBox.ItemContainerStyle>
                        <ListBox.ItemTemplate>
                            <DataTemplate>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='124'/>
                                        <ColumnDefinition Width='*'/>
                                        <ColumnDefinition Width='84'/>
                                    </Grid.ColumnDefinitions>

                                    <StackPanel Grid.Column='0' VerticalAlignment='Top'>
                                        <Border Background='{Binding VerdictBg}' CornerRadius='5' Padding='7,3.5' HorizontalAlignment='Left'>
                                            <TextBlock Text='{Binding VerdictBadgeText}' Foreground='{Binding VerdictFg}' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                        </Border>
                                        <TextBlock Text='{Binding Badge}' Foreground='#A1A1AA' FontSize='9.5' FontFamily='Consolas' Margin='1,4,0,0'/>
                                    </StackPanel>

                                    <StackPanel Grid.Column='1' Margin='8,0,12,0'>
                                        <TextBlock Text='{Binding Title}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding VerdictReason}' Foreground='#FBBF24' FontSize='11.5' Margin='0,2.5,0,0' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding Details}' Foreground='#71717A' FontSize='10.5' FontFamily='Consolas' Margin='0,3,0,0' TextWrapping='Wrap'/>
                                    </StackPanel>

                                    <TextBlock Grid.Column='2' Text='{Binding Time}' Foreground='#71717A' FontSize='11' FontFamily='Consolas' HorizontalAlignment='Right' VerticalAlignment='Top'/>
                                </Grid>
                            </DataTemplate>
                        </ListBox.ItemTemplate>
                    </ListBox>
                </Grid>

                <Border Grid.Row='2' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,1,0,0' Padding='14,0'>
                    <Grid>
                        <TextBlock x:Name='SecurityInspectorText' Text='Select an alert above to inspect, mark Safe (leave alone), keep watching, or flag as Threat.'
                                   Foreground='#A1A1AA' FontSize='11.5' FontFamily='Consolas' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' Margin='0,0,470,0'/>
                        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                            <Button x:Name='SecInspectBtn' Style='{StaticResource GoldActionBtn}' Content='Inspect' Padding='10,5' FontSize='11.5' Margin='0,0,6,0'/>
                            <Button x:Name='SecSafeBtn' Style='{StaticResource DarkPillBtn}' Content='✓ Mark Safe' Foreground='#34D399' Padding='10,5' FontSize='11.5' Margin='0,0,6,0'/>
                            <Button x:Name='SecSuspBtn' Style='{StaticResource DarkPillBtn}' Content='⚠ Watch' Foreground='#FBBF24' Padding='10,5' FontSize='11.5' Margin='0,0,6,0'/>
                            <Button x:Name='SecThreatBtn' Style='{StaticResource DarkPillBtn}' Content='✖ Threat' Foreground='#F87171' Padding='10,5' FontSize='11.5' Margin='0,0,6,0'/>
                            <Button x:Name='SecOpenLocBtn' Style='{StaticResource DarkPillBtn}' Content='Folder' Padding='10,5' FontSize='11.5'/>
                        </StackPanel>
                    </Grid>
                </Border>
            </Grid>

            <!-- VIEW 2: HIDDEN BACKGROUND PROCESSES X-RAY -->
            <Grid x:Name='ViewHidden' Visibility='Collapsed'>
                <Grid.RowDefinitions>
                    <RowDefinition Height='44'/>
                    <RowDefinition Height='*'/>
                    <RowDefinition Height='46'/>
                </Grid.RowDefinitions>

                <Border Grid.Row='0' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,0,0,1' Padding='14,0'>
                    <Grid>
                        <TextBlock x:Name='HiddenSummaryText' Text='Scanning windowless background processes...' Foreground='#D4D4D8' FontSize='12.5' FontWeight='Medium' VerticalAlignment='Center'/>
                        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                            <CheckBox x:Name='HiddenOnlyNetCheck' Content='Only with external network' Foreground='#A1A1AA' FontSize='12' Margin='0,0,16,0' VerticalAlignment='Center'/>
                            <CheckBox x:Name='HiddenNoMsCheck' Content='Hide Microsoft processes' Foreground='#A1A1AA' FontSize='12' VerticalAlignment='Center'/>
                        </StackPanel>
                    </Grid>
                </Border>

                <ListBox x:Name='HiddenListBox' Grid.Row='1' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                            <Setter Property='Template'>
                                <Setter.Value>
                                    <ControlTemplate TargetType='ListBoxItem'>
                                        <Border x:Name='Bd' CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9' Cursor='Hand'>
                                            <ContentPresenter/>
                                        </Border>
                                        <ControlTemplate.Triggers>
                                            <Trigger Property='IsSelected' Value='True'>
                                                <Setter TargetName='Bd' Property='BorderBrush' Value='#D5A449'/>
                                                <Setter TargetName='Bd' Property='Background' Value='#262630'/>
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </Setter.Value>
                            </Setter>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='190'/>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='Auto'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0' VerticalAlignment='Center'>
                                    <TextBlock Text='{Binding ProcessName}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                                    <Border Background='{Binding TrustBg}' CornerRadius='4' Padding='6,2' HorizontalAlignment='Left' Margin='0,4,0,0'>
                                        <TextBlock Text='{Binding TrustText}' Foreground='{Binding TrustFg}' FontSize='10' FontWeight='Bold'/>
                                    </Border>
                                </StackPanel>
                                <StackPanel Grid.Column='1' Margin='10,0'>
                                    <TextBlock Text='{Binding ServiceOrRole}' Foreground='#E4E4E7' FontSize='12' TextWrapping='Wrap'/>
                                    <TextBlock Text='{Binding SummaryLine}' Foreground='#A1A1AA' FontSize='11' FontFamily='Consolas' Margin='0,3,0,0' TextWrapping='Wrap'/>
                                    <TextBlock Text='{Binding CommandLine}' Foreground='#71717A' FontSize='10.5' FontFamily='Consolas' Margin='0,3,0,0' TextTrimming='CharacterEllipsis'/>
                                </StackPanel>
                            </Grid>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>

                <Border Grid.Row='2' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,1,0,0' Padding='14,0'>
                    <Grid>
                        <TextBlock x:Name='HiddenInspectorText' Text='Select any hidden process above to inspect path, open its folder, mute, or terminate.'
                                   Foreground='#A1A1AA' FontSize='11.5' FontFamily='Consolas' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' Margin='0,0,340,0'/>
                        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                            <Button x:Name='HiddenOpenLocBtn' Style='{StaticResource DarkPillBtn}' Content='Open Folder' Margin='0,0,8,0'/>
                            <Button x:Name='HiddenMuteBtn' Style='{StaticResource DarkPillBtn}' Content='Mute' Margin='0,0,8,0'/>
                            <Button x:Name='HiddenKillBtn' Style='{StaticResource DarkPillBtn}' Content='End Process' Foreground='#F87171'/>
                        </StackPanel>
                    </Grid>
                </Border>
            </Grid>

            <!-- VIEW 3: NETWORK & HARDWARE PRIVACY -->
            <Grid x:Name='ViewNetwork' Visibility='Collapsed'>
                <Grid.RowDefinitions>
                    <RowDefinition Height='46'/>
                    <RowDefinition Height='*'/>
                </Grid.RowDefinitions>

                <Border Grid.Row='0' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,0,0,1' Padding='14,0'>
                    <Grid>
                        <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                            <Button x:Name='SubConnsBtn' Style='{StaticResource NavTabBtn}' Background='#2E2E37' Foreground='#F4F4F5' Content='Outbound (0)'/>
                            <Button x:Name='SubListenBtn' Style='{StaticResource NavTabBtn}' Content='Listening Ports (0)'/>
                            <Button x:Name='SubPrivacyBtn' Style='{StaticResource NavTabBtn}' Content='Mic / Cam / Loc (0)'/>
                        </StackPanel>
                        <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                            <Border Background='#22222A' BorderBrush='#30303B' BorderThickness='1' CornerRadius='5' Padding='8,3' Margin='0,0,6,0'>
                                <TextBlock x:Name='MicBannerText' Text='Mic: Idle' FontSize='11' FontFamily='Consolas' Foreground='#34D399'/>
                            </Border>
                            <Border Background='#22222A' BorderBrush='#30303B' BorderThickness='1' CornerRadius='5' Padding='8,3' Margin='0,0,6,0'>
                                <TextBlock x:Name='CamBannerText' Text='Cam: Idle' FontSize='11' FontFamily='Consolas' Foreground='#34D399'/>
                            </Border>
                            <Border Background='#22222A' BorderBrush='#30303B' BorderThickness='1' CornerRadius='5' Padding='8,3'>
                                <TextBlock x:Name='LocBannerText' Text='Location: Idle' FontSize='11' FontFamily='Consolas' Foreground='#A1A1AA'/>
                            </Border>
                        </StackPanel>
                    </Grid>
                </Border>

                <ListBox x:Name='ConnsListBox' Grid.Row='1' Visibility='Visible' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='108'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='{Binding VisibilityBg}' CornerRadius='5' Padding='7,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding VisibilityTag}' Foreground='{Binding VisibilityFg}' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding DisplayProcess}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding EndpointLine}' Foreground='#34D399' FontSize='12' FontFamily='Consolas' Margin='0,2,0,0' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding TrustMeta}' Foreground='#A1A1AA' FontSize='11' Margin='0,2,0,0'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>

                <ListBox x:Name='ListenListBox' Grid.Row='1' Visibility='Collapsed' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='92'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='#2E2218' CornerRadius='5' Padding='7,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding LocalPort}' Foreground='#FBBF24' FontSize='11' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding DisplayProcess}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding BindLine}' Foreground='#D4D4D8' FontSize='12' FontFamily='Consolas' Margin='0,2,0,0'/>
                                        <TextBlock Text='{Binding TrustMeta}' Foreground='#71717A' FontSize='11' Margin='0,2,0,0'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>

                <ListBox x:Name='PrivacyListBox' Grid.Row='1' Visibility='Collapsed' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='118'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='{Binding BadgeBg}' CornerRadius='5' Padding='8,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding StatusBadge}' Foreground='{Binding BadgeFg}' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding AppName}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                                        <TextBlock Text='{Binding DetailsLine}' Foreground='#A1A1AA' FontSize='11.5' Margin='0,2,0,0' TextWrapping='Wrap'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>
            </Grid>

            <!-- VIEW 4: STARTUP, SCHEDULED TASKS & FILE DROPS -->
            <Grid x:Name='ViewStartup' Visibility='Collapsed'>
                <Grid.RowDefinitions>
                    <RowDefinition Height='46'/>
                    <RowDefinition Height='*'/>
                </Grid.RowDefinitions>

                <Border Grid.Row='0' Background='#1B1B20' BorderBrush='#27272E' BorderThickness='0,0,0,1' Padding='14,0'>
                    <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                        <Button x:Name='SubStartupBtn' Style='{StaticResource NavTabBtn}' Background='#2E2E37' Foreground='#F4F4F5' Content='Startup Apps (0)'/>
                        <Button x:Name='SubTasksBtn' Style='{StaticResource NavTabBtn}' Content='Running Tasks (0)'/>
                        <Button x:Name='SubDropsBtn' Style='{StaticResource NavTabBtn}' Content='Temp / Drops (0)'/>
                    </StackPanel>
                </Border>

                <ListBox x:Name='StartupListBox' Grid.Row='1' Visibility='Visible' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='135'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='{Binding KindBg}' CornerRadius='5' Padding='8,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding Kind}' Foreground='{Binding KindFg}' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding Name}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                                        <TextBlock Text='{Binding MetaLine}' Foreground='#A1A1AA' FontSize='11.5' Margin='0,2,0,0'/>
                                        <TextBlock Text='{Binding Command}' Foreground='#71717A' FontSize='11' FontFamily='Consolas' Margin='0,3,0,0' TextWrapping='Wrap'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>

                <ListBox x:Name='TasksListBox' Grid.Row='1' Visibility='Collapsed' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='115'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='#29233B' CornerRadius='5' Padding='8,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding State}' Foreground='#A5B4FC' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding Name}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                                        <TextBlock Text='{Binding Description}' Foreground='#A1A1AA' FontSize='11.5' Margin='0,2,0,0' TextWrapping='Wrap'/>
                                        <TextBlock Text='{Binding Command}' Foreground='#71717A' FontSize='10.5' FontFamily='Consolas' Margin='0,3,0,0'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>

                <ListBox x:Name='DropsListBox' Grid.Row='1' Visibility='Collapsed' Background='Transparent' BorderThickness='0'
                         ScrollViewer.HorizontalScrollBarVisibility='Disabled' Padding='14,10'>
                    <ListBox.ItemContainerStyle>
                        <Style TargetType='ListBoxItem'>
                            <Setter Property='HorizontalContentAlignment' Value='Stretch'/>
                            <Setter Property='Padding' Value='0'/>
                            <Setter Property='Margin' Value='0,0,0,6'/>
                            <Setter Property='Background' Value='Transparent'/>
                        </Style>
                    </ListBox.ItemContainerStyle>
                    <ListBox.ItemTemplate>
                        <DataTemplate>
                            <Border CornerRadius='8' Background='#202025' BorderBrush='#2A2A33' BorderThickness='1' Padding='12,9'>
                                <Grid>
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width='115'/>
                                        <ColumnDefinition Width='*'/>
                                    </Grid.ColumnDefinitions>
                                    <Border Grid.Column='0' Background='#381E22' CornerRadius='5' Padding='8,4' HorizontalAlignment='Left' VerticalAlignment='Top'>
                                        <TextBlock Text='{Binding State}' Foreground='#F87171' FontSize='10' FontWeight='Bold' FontFamily='Consolas'/>
                                    </Border>
                                    <StackPanel Grid.Column='1' Margin='8,0,0,0'>
                                        <TextBlock Text='{Binding Name}' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                                        <TextBlock Text='{Binding Description}' Foreground='#A1A1AA' FontSize='11.5' Margin='0,2,0,0'/>
                                        <TextBlock Text='{Binding Command}' Foreground='#71717A' FontSize='10.5' FontFamily='Consolas' Margin='0,3,0,0'/>
                                    </StackPanel>
                                </Grid>
                            </Border>
                        </DataTemplate>
                    </ListBox.ItemTemplate>
                </ListBox>
            </Grid>
            </Grid>
        </Grid>

        <!-- 5. BOTTOM CONTROL & PRIVACY FOOTER -->
        <Border Grid.Row='4' Background='#1F1F24' BorderBrush='#2A2A32' BorderThickness='0,1,0,0' Padding='16,0'>
            <Grid>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width='Auto'/>
                    <ColumnDefinition Width='*'/>
                    <ColumnDefinition Width='Auto'/>
                </Grid.ColumnDefinitions>

                <StackPanel Grid.Column='0' Orientation='Horizontal' VerticalAlignment='Center'>
                    <TextBlock x:Name='DiskFreeText' Text='0.0 GB free' Foreground='#A1A1AA' FontSize='12' FontFamily='Consolas' VerticalAlignment='Center'/>
                    <TextBlock Text='  •  RAM-Only' Foreground='#34D399' FontSize='11.5' VerticalAlignment='Center' Margin='4,0,8,0'/>
                    <TextBlock x:Name='CycleStatusText' Text='' Foreground='#D5A449' FontSize='11.5' FontFamily='Consolas' VerticalAlignment='Center'/>
                </StackPanel>

                <StackPanel Grid.Column='2' Orientation='Horizontal' VerticalAlignment='Center'>
                    <Button x:Name='ClearFeedBtn' Style='{StaticResource DarkPillBtn}' Content='↺ Clear' Padding='10,4' Margin='0,0,12,0' ToolTip='Clear visual activity feed'/>

                    <TextBlock Text='Mask IPs (###)' Foreground='#A1A1AA' FontSize='12' VerticalAlignment='Center' Margin='0,0,7,0'/>
                    <ToggleButton x:Name='IpMaskToggle' Style='{StaticResource PillSwitchStyle}' IsChecked='True' VerticalAlignment='Center' Margin='0,0,14,0'
                                  ToolTip='Toggle real-time IP masking across all views and exported snapshots'/>

                    <TextBlock Text='Deep Hidden' Foreground='#A1A1AA' FontSize='12' VerticalAlignment='Center' Margin='0,0,7,0'/>
                    <ToggleButton x:Name='DeepBgToggle' Style='{StaticResource PillSwitchStyle}' IsChecked='True' VerticalAlignment='Center' Margin='0,0,14,0'
                                  ToolTip='Show silent background process spawns, scheduled tasks &amp; telemetry'/>

                    <TextBlock Text='Startup' Foreground='#A1A1AA' FontSize='12' VerticalAlignment='Center' Margin='0,0,7,0'/>
                    <ToggleButton x:Name='StartupToggle' Style='{StaticResource PillSwitchStyle}' IsChecked='True' VerticalAlignment='Center' Margin='0,0,14,0'
                                  ToolTip='Launch Angel Core Logger automatically when Windows starts'/>

                    <Border Background='#141418' BorderBrush='#2E2E37' BorderThickness='1' CornerRadius='7' Padding='2' VerticalAlignment='Center'>
                        <StackPanel Orientation='Horizontal'>
                            <Button x:Name='LiveModeBtn' Content='Live' FontSize='11.5' FontWeight='SemiBold' Padding='10,3' BorderThickness='0' Cursor='Hand'
                                    Background='#2E2E37' Foreground='#F4F4F5'/>
                            <Button x:Name='PauseModeBtn' Content='Pause' FontSize='11.5' FontWeight='SemiBold' Padding='10,3' BorderThickness='0' Cursor='Hand'
                                    Background='Transparent' Foreground='#71717A'/>
                        </StackPanel>
                    </Border>
                </StackPanel>
            </Grid>
        </Border>
    </Grid>
</Border>";

            Border root = (Border)XamlReader.Parse(xaml);
            this.Content = root;

            string icoPath = Path.Combine(_exeDir, "AngelSystemLoggerPro.ico");
            if (File.Exists(icoPath))
            {
                try { this.Icon = new BitmapImage(new Uri(icoPath, UriKind.Absolute)); } catch { }
            }

            // Bind Titlebar controls
            _privBadge = (Border)root.FindName("PrivBadge");
            _privBadgeText = (TextBlock)root.FindName("PrivBadgeText");
            _vitalsText = (TextBlock)root.FindName("VitalsText");
            if (ProcessActionHelper.IsAdministrator())
            {
                _privBadge.Background = ProcessActionHelper.MakeFrozenBrush("#162E28");
                _privBadge.BorderBrush = ProcessActionHelper.MakeFrozenBrush("#10B981");
                _privBadgeText.Text = "ADMIN ELEVATED";
                _privBadgeText.Foreground = ProcessActionHelper.MakeFrozenBrush("#34D399");
            }

            ((Button)root.FindName("TrayBtn")).Click += (s, e) => HideToTrayWithHint();

            // Primary Navigation tabs & views
            _navActivityBtn = (Button)root.FindName("NavActivityBtn");
            _navSecurityBtn = (Button)root.FindName("NavSecurityBtn");

            _viewActivity = (Grid)root.FindName("ViewActivity");
            _viewSecurity = (Grid)root.FindName("ViewSecurity");
            _viewHidden = (Grid)root.FindName("ViewHidden");
            _viewNetwork = (Grid)root.FindName("ViewNetwork");
            _viewStartup = (Grid)root.FindName("ViewStartup");

            _navActivityBtn.Click += (s, e) => { SwitchMainTab("ACTIVITY"); UpdateCategorySubBarVisibility(); };
            _navSecurityBtn.Click += (s, e) => SwitchMainTab("SECURITY");

            // Contextual sub-bar buttons under the 5 filter cards
            _categorySubBar = (Border)root.FindName("CategorySubBar");
            _catSubFeedBtn = (Button)root.FindName("CatSubFeedBtn");
            _catSubHiddenProcsBtn = (Button)root.FindName("CatSubHiddenProcsBtn");
            _catSubOutBtn = (Button)root.FindName("CatSubOutBtn");
            _catSubListenBtn = (Button)root.FindName("CatSubListenBtn");
            _catSubPrivacyBtn = (Button)root.FindName("CatSubPrivacyBtn");
            _catSubStartupBtn = (Button)root.FindName("CatSubStartupBtn");
            _catSubTasksBtn = (Button)root.FindName("CatSubTasksBtn");
            _catSubDropsBtn = (Button)root.FindName("CatSubDropsBtn");

            _catSubFeedBtn.Click += (s, e) => SwitchCategorySubMode("FEED");
            _catSubHiddenProcsBtn.Click += (s, e) => SwitchCategorySubMode("HIDDEN_PROCS");
            _catSubOutBtn.Click += (s, e) => SwitchCategorySubMode("NET_OUT");
            _catSubListenBtn.Click += (s, e) => SwitchCategorySubMode("NET_LISTEN");
            _catSubPrivacyBtn.Click += (s, e) => SwitchCategorySubMode("PRIVACY");
            _catSubStartupBtn.Click += (s, e) => SwitchCategorySubMode("STARTUP");
            _catSubTasksBtn.Click += (s, e) => SwitchCategorySubMode("TASKS");
            _catSubDropsBtn.Click += (s, e) => SwitchCategorySubMode("DROPS");

            // Security Alerts view bindings
            _securitySummaryText = (TextBlock)root.FindName("SecuritySummaryText");
            _securityShowReviewedCheck = (CheckBox)root.FindName("SecurityShowReviewedCheck");
            _securityEmptyPanel = (Border)root.FindName("SecurityEmptyPanel");
            _securityListBox = (ListBox)root.FindName("SecurityListBox");
            _securityInspectorText = (TextBlock)root.FindName("SecurityInspectorText");

            _securityShowReviewedCheck.Click += (s, e) =>
            {
                _showReviewedSecurity = _securityShowReviewedCheck.IsChecked == true;
                if (_securityView != null) _securityView.Refresh();
                UpdateSecurityCounters();
            };
            ((Button)root.FindName("SecurityClearSafeBtn")).Click += (s, e) =>
            {
                for (int i = _securityAlerts.Count - 1; i >= 0; i--)
                {
                    if (_securityAlerts[i].Verdict == "SAFE" || _securityAlerts[i].Verdict == "TRUSTED")
                        _securityAlerts.RemoveAt(i);
                }
                UpdateSecurityCounters();
            };
            _securityListBox.SelectionChanged += (s, e) =>
            {
                _selectedSecurityAlert = _securityListBox.SelectedItem as ActivityEventItem;
                if (_selectedSecurityAlert != null)
                {
                    _securityInspectorText.Text = string.Format("{0} | {1} | {2}",
                        _selectedSecurityAlert.VerdictBadgeText,
                        string.IsNullOrEmpty(_selectedSecurityAlert.ProcessName) ? _selectedSecurityAlert.Badge : _selectedSecurityAlert.ProcessName,
                        _selectedSecurityAlert.VerdictReason);
                }
            };
            _securityListBox.MouseDoubleClick += (s, e) =>
            {
                if (_selectedSecurityAlert != null) OpenEventInspectorDialog(_selectedSecurityAlert);
            };
            ((Button)root.FindName("SecInspectBtn")).Click += (s, e) =>
            {
                if (_selectedSecurityAlert != null) OpenEventInspectorDialog(_selectedSecurityAlert);
            };
            ((Button)root.FindName("SecSafeBtn")).Click += (s, e) =>
            {
                if (_selectedSecurityAlert != null && !string.IsNullOrEmpty(_selectedSecurityAlert.ProcessName))
                    SetProcessVerdict(_selectedSecurityAlert.ProcessName, "SAFE");
            };
            ((Button)root.FindName("SecSuspBtn")).Click += (s, e) =>
            {
                if (_selectedSecurityAlert != null && !string.IsNullOrEmpty(_selectedSecurityAlert.ProcessName))
                    SetProcessVerdict(_selectedSecurityAlert.ProcessName, "SUSPICIOUS");
            };
            ((Button)root.FindName("SecThreatBtn")).Click += (s, e) =>
            {
                if (_selectedSecurityAlert != null && !string.IsNullOrEmpty(_selectedSecurityAlert.ProcessName))
                    SetProcessVerdict(_selectedSecurityAlert.ProcessName, "THREAT");
            };
            ((Button)root.FindName("SecOpenLocBtn")).Click += (s, e) =>
            {
                if (_selectedSecurityAlert != null) ProcessActionHelper.OpenFileLocation(_selectedSecurityAlert.ProcessPath);
            };

            // Search & Top actions
            _searchBox = (TextBox)root.FindName("SearchBox");
            _searchWatermark = (TextBlock)root.FindName("SearchWatermark");
            _searchClearBtn = (Button)root.FindName("SearchClearBtn");
            _engineStatusDot = (Ellipse)root.FindName("EngineStatusDot");
            _engineStatusText = (TextBlock)root.FindName("EngineStatusText");

            _searchBox.TextChanged += (s, e) =>
            {
                _searchQuery = (_searchBox.Text ?? "").Trim();
                bool empty = string.IsNullOrEmpty(_searchQuery);
                _searchWatermark.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
                _searchClearBtn.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
                RefreshAllViews();
            };
            _searchClearBtn.Click += (s, e) => { _searchBox.Text = ""; };

            ((Button)root.FindName("ExportPdfTopBtn")).Click += (s, e) => ExportFullPdfReport();
            _deepScanBtn = (Button)root.FindName("DeepScanBtn");
            _deepScanBtn.Click += (s, e) => TriggerDeepScan();

            _versionBadgeText = (TextBlock)root.FindName("VersionBadgeText");
            if (_versionBadgeText != null) _versionBadgeText.Text = "v" + UpdateService.CurrentVersion;
            _vitalsBadgeBorder = (Border)root.FindName("VitalsBadgeBorder");
            _schematicColumn = (ColumnDefinition)root.FindName("SchematicColumn");
            _telemetrySchematicCanvas = (Canvas)root.FindName("TelemetrySchematicCanvas");

            // Clickable Stat Filter Cards (5 combined cards)
            _statAllCard = (Border)root.FindName("StatAllCard");
            _statHiddenCard = (Border)root.FindName("StatHiddenCard");
            _statNetCard = (Border)root.FindName("StatNetCard");
            _statAppCard = (Border)root.FindName("StatAppCard");
            _statPrivCard = (Border)root.FindName("StatPrivCard");

            _statAllText = (TextBlock)root.FindName("StatAllText");
            _statHiddenText = (TextBlock)root.FindName("StatHiddenText");
            _statNetText = (TextBlock)root.FindName("StatNetText");
            _statAppText = (TextBlock)root.FindName("StatAppText");
            _statPrivText = (TextBlock)root.FindName("StatPrivText");

            _statAllCard.MouseLeftButtonUp += (s, e) => SelectCategoryFilter("ALL");
            _statHiddenCard.MouseLeftButtonUp += (s, e) => SelectCategoryFilter("HIDDEN");
            _statNetCard.MouseLeftButtonUp += (s, e) => SelectCategoryFilter("NETWORK_DNS");
            _statAppCard.MouseLeftButtonUp += (s, e) => SelectCategoryFilter("APP_WIN");
            _statPrivCard.MouseLeftButtonUp += (s, e) => SelectCategoryFilter("PRIV_SYS");

            // Activity Feed (click any card to open dedicated Event Inspector popup window)
            _emptyStatePanel = (Border)root.FindName("EmptyStatePanel");
            _eventsListBox = (ListBox)root.FindName("EventsListBox");

            _eventsListBox.PreviewMouseLeftButtonUp += (s, e) =>
            {
                DependencyObject dep = e.OriginalSource as DependencyObject;
                while (dep != null && !(dep is ListBoxItem))
                {
                    dep = VisualTreeHelper.GetParent(dep);
                }
                ListBoxItem lbi = dep as ListBoxItem;
                if (lbi != null)
                {
                    ActivityEventItem clickedItem = lbi.DataContext as ActivityEventItem;
                    if (clickedItem != null)
                    {
                        OpenEventInspectorDialog(clickedItem);
                    }
                }
            };
            _eventsListBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    ActivityEventItem sel = _eventsListBox.SelectedItem as ActivityEventItem;
                    if (sel != null) OpenEventInspectorDialog(sel);
                }
            };

            // Hidden Background view
            _hiddenSummaryText = (TextBlock)root.FindName("HiddenSummaryText");
            _hiddenOnlyNetCheck = (CheckBox)root.FindName("HiddenOnlyNetCheck");
            _hiddenNoMsCheck = (CheckBox)root.FindName("HiddenNoMsCheck");
            _hiddenListBox = (ListBox)root.FindName("HiddenListBox");
            _hiddenInspectorText = (TextBlock)root.FindName("HiddenInspectorText");

            _hiddenOnlyNetCheck.Click += (s, e) => { _onlyHiddenWithNet = _hiddenOnlyNetCheck.IsChecked == true; if (_hiddenView != null) _hiddenView.Refresh(); };
            _hiddenNoMsCheck.Click += (s, e) => { _hideMicrosoftHidden = _hiddenNoMsCheck.IsChecked == true; if (_hiddenView != null) _hiddenView.Refresh(); };
            _hiddenListBox.SelectionChanged += (s, e) =>
            {
                _selectedHidden = _hiddenListBox.SelectedItem as HiddenProcessItem;
                if (_selectedHidden != null)
                {
                    _hiddenInspectorText.Text = string.Format("PID {0} | Path: {1}",
                        _selectedHidden.Pid,
                        string.IsNullOrEmpty(_selectedHidden.ProcessPath) ? "Protected System Process" : _selectedHidden.ProcessPath);
                }
            };
            ((Button)root.FindName("HiddenOpenLocBtn")).Click += (s, e) =>
            {
                if (_selectedHidden != null) ProcessActionHelper.OpenFileLocation(_selectedHidden.ProcessPath);
            };
            ((Button)root.FindName("HiddenMuteBtn")).Click += (s, e) =>
            {
                if (_selectedHidden != null) MuteProcess(_selectedHidden.ProcessName);
            };
            ((Button)root.FindName("HiddenKillBtn")).Click += (s, e) =>
            {
                if (_selectedHidden != null)
                {
                    if (ProcessActionHelper.TryKillProcess(_selectedHidden.Pid, _selectedHidden.ProcessName, this))
                        TriggerDeepScan();
                }
            };

            // Network & Privacy sub-tabs
            _subConnsBtn = (Button)root.FindName("SubConnsBtn");
            _subListenBtn = (Button)root.FindName("SubListenBtn");
            _subPrivacyBtn = (Button)root.FindName("SubPrivacyBtn");
            _connsListBox = (ListBox)root.FindName("ConnsListBox");
            _listenListBox = (ListBox)root.FindName("ListenListBox");
            _privacyListBox = (ListBox)root.FindName("PrivacyListBox");
            _micBannerText = (TextBlock)root.FindName("MicBannerText");
            _camBannerText = (TextBlock)root.FindName("CamBannerText");
            _locBannerText = (TextBlock)root.FindName("LocBannerText");

            _subConnsBtn.Click += (s, e) => SwitchNetSubTab("CONNS");
            _subListenBtn.Click += (s, e) => SwitchNetSubTab("LISTEN");
            _subPrivacyBtn.Click += (s, e) => SwitchNetSubTab("PRIVACY");

            // Startup & Tasks sub-tabs
            _subStartupBtn = (Button)root.FindName("SubStartupBtn");
            _subTasksBtn = (Button)root.FindName("SubTasksBtn");
            _subDropsBtn = (Button)root.FindName("SubDropsBtn");
            _startupListBox = (ListBox)root.FindName("StartupListBox");
            _tasksListBox = (ListBox)root.FindName("TasksListBox");
            _dropsListBox = (ListBox)root.FindName("DropsListBox");

            _subStartupBtn.Click += (s, e) => SwitchStartSubTab("STARTUP");
            _subTasksBtn.Click += (s, e) => SwitchStartSubTab("TASKS");
            _subDropsBtn.Click += (s, e) => SwitchStartSubTab("DROPS");

            // Footer & Top Settings controls
            _diskFreeText = (TextBlock)root.FindName("DiskFreeText");
            _cycleStatusText = (TextBlock)root.FindName("CycleStatusText");
            _settingsBtn = (Button)root.FindName("SettingsBtn");
            _ipMaskToggle = (ToggleButton)root.FindName("IpMaskToggle");
            _deepBgToggle = (ToggleButton)root.FindName("DeepBgToggle");
            _startupToggle = (ToggleButton)root.FindName("StartupToggle");
            _liveModeBtn = (Button)root.FindName("LiveModeBtn");
            _pauseModeBtn = (Button)root.FindName("PauseModeBtn");

            _ipMaskToggle.IsChecked = _settings.MaskIp;
            _deepBgToggle.IsChecked = _settings.DeepHiddenMode;
            _startupToggle.IsChecked = _settings.StartWithWindows;
            UpdateSettingsButtonLabel();

            _settingsBtn.Click += (s, e) => OpenSettingsDialog();
            ((Button)root.FindName("ClearFeedBtn")).Click += (s, e) => ClearLiveFeed();

            _ipMaskToggle.Click += (s, e) =>
            {
                _settings.MaskIp = (_ipMaskToggle.IsChecked == true);
                _settings.Save();
                ApplyIpMaskToCollections();
            };

            _deepBgToggle.Click += (s, e) =>
            {
                _settings.DeepHiddenMode = (_deepBgToggle.IsChecked == true);
                _settings.Save();
                if (_eventsView != null) _eventsView.Refresh();
            };

            _startupToggle.Click += (s, e) =>
            {
                bool enable = (_startupToggle.IsChecked == true);
                _settings.StartWithWindows = enable;
                _settings.Save();
                StartupManager.SetStartupRegistry(_exePath, enable, _settings.StartMinimizedToTray);
                AddSyntheticEvent("SECURITY", enable ? "STARTUP ON" : "STARTUP OFF",
                    enable ? "Angel Core Logger enabled in Windows Startup Apps" : "Angel Core Logger removed from Windows Startup Apps",
                    "Saved permanently to settings.json & HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run",
                    "Path: " + _exePath,
                    enable ? "Success" : "Warning");
            };

            _liveModeBtn.Click += (s, e) => SetPauseState(false);
            _pauseModeBtn.Click += (s, e) => SetPauseState(true);
        }

        private void ApplyIpMaskToCollections()
        {
            foreach (ActivityEventItem item in _allEvents) item.MaskIp = _settings.MaskIp;
            foreach (HiddenProcessItem hp in _hiddenProcesses) hp.MaskIp = _settings.MaskIp;
            foreach (NetworkConnectionItem nc in _connections) nc.MaskIp = _settings.MaskIp;
            foreach (ListeningPortItem lp in _listeningPorts) lp.MaskIp = _settings.MaskIp;
        }

        private void SwitchMainTab(string tab)
        {
            _activeMainTab = tab;
            _viewActivity.Visibility = (tab == "ACTIVITY") ? Visibility.Visible : Visibility.Collapsed;
            _viewSecurity.Visibility = (tab == "SECURITY") ? Visibility.Visible : Visibility.Collapsed;
            _viewHidden.Visibility = (tab == "HIDDEN") ? Visibility.Visible : Visibility.Collapsed;
            _viewNetwork.Visibility = (tab == "NETWORK") ? Visibility.Visible : Visibility.Collapsed;
            _viewStartup.Visibility = (tab == "STARTUP") ? Visibility.Visible : Visibility.Collapsed;

            bool isSecurity = (tab == "SECURITY");
            StyleTabButton(_navActivityBtn, !isSecurity);
            StyleTabButton(_navSecurityBtn, isSecurity);

            if (isSecurity && _categorySubBar != null)
            {
                _categorySubBar.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateCategorySubBarVisibility()
        {
            if (_categorySubBar == null) return;
            if (_activeMainTab == "SECURITY" || _selectedCategory == "ALL" || _selectedCategory == "APP_WIN")
            {
                _categorySubBar.Visibility = Visibility.Collapsed;
                return;
            }

            _categorySubBar.Visibility = Visibility.Visible;
            _catSubHiddenProcsBtn.Visibility = (_selectedCategory == "HIDDEN") ? Visibility.Visible : Visibility.Collapsed;
            _catSubOutBtn.Visibility = (_selectedCategory == "NETWORK_DNS") ? Visibility.Visible : Visibility.Collapsed;
            _catSubListenBtn.Visibility = (_selectedCategory == "NETWORK_DNS") ? Visibility.Visible : Visibility.Collapsed;
            _catSubPrivacyBtn.Visibility = (_selectedCategory == "PRIV_SYS") ? Visibility.Visible : Visibility.Collapsed;
            _catSubStartupBtn.Visibility = (_selectedCategory == "PRIV_SYS") ? Visibility.Visible : Visibility.Collapsed;
            _catSubTasksBtn.Visibility = (_selectedCategory == "PRIV_SYS") ? Visibility.Visible : Visibility.Collapsed;
            _catSubDropsBtn.Visibility = (_selectedCategory == "PRIV_SYS") ? Visibility.Visible : Visibility.Collapsed;

            StyleCategorySubButtons();
        }

        private void SwitchCategorySubMode(string mode)
        {
            _activeSubMode = mode;
            if (mode == "FEED")
            {
                SwitchMainTab("ACTIVITY");
            }
            else if (mode == "HIDDEN_PROCS")
            {
                SwitchMainTab("HIDDEN");
            }
            else if (mode == "NET_OUT")
            {
                SwitchMainTab("NETWORK");
                SwitchNetSubTab("CONNS");
            }
            else if (mode == "NET_LISTEN")
            {
                SwitchMainTab("NETWORK");
                SwitchNetSubTab("LISTEN");
            }
            else if (mode == "PRIVACY")
            {
                SwitchMainTab("NETWORK");
                SwitchNetSubTab("PRIVACY");
            }
            else if (mode == "STARTUP")
            {
                SwitchMainTab("STARTUP");
                SwitchStartSubTab("STARTUP");
            }
            else if (mode == "TASKS")
            {
                SwitchMainTab("STARTUP");
                SwitchStartSubTab("TASKS");
            }
            else if (mode == "DROPS")
            {
                SwitchMainTab("STARTUP");
                SwitchStartSubTab("DROPS");
            }
            UpdateCategorySubBarVisibility();
        }

        private void StyleCategorySubButtons()
        {
            StyleTabButton(_catSubFeedBtn, _activeSubMode == "FEED");
            StyleTabButton(_catSubHiddenProcsBtn, _activeSubMode == "HIDDEN_PROCS");
            StyleTabButton(_catSubOutBtn, _activeSubMode == "NET_OUT");
            StyleTabButton(_catSubListenBtn, _activeSubMode == "NET_LISTEN");
            StyleTabButton(_catSubPrivacyBtn, _activeSubMode == "PRIVACY");
            StyleTabButton(_catSubStartupBtn, _activeSubMode == "STARTUP");
            StyleTabButton(_catSubTasksBtn, _activeSubMode == "TASKS");
            StyleTabButton(_catSubDropsBtn, _activeSubMode == "DROPS");
        }

        private void SwitchNetSubTab(string sub)
        {
            _activeNetSubTab = sub;
            _connsListBox.Visibility = (sub == "CONNS") ? Visibility.Visible : Visibility.Collapsed;
            _listenListBox.Visibility = (sub == "LISTEN") ? Visibility.Visible : Visibility.Collapsed;
            _privacyListBox.Visibility = (sub == "PRIVACY") ? Visibility.Visible : Visibility.Collapsed;

            StyleTabButton(_subConnsBtn, sub == "CONNS");
            StyleTabButton(_subListenBtn, sub == "LISTEN");
            StyleTabButton(_subPrivacyBtn, sub == "PRIVACY");
        }

        private void SwitchStartSubTab(string sub)
        {
            _activeStartSubTab = sub;
            _startupListBox.Visibility = (sub == "STARTUP") ? Visibility.Visible : Visibility.Collapsed;
            _tasksListBox.Visibility = (sub == "TASKS") ? Visibility.Visible : Visibility.Collapsed;
            _dropsListBox.Visibility = (sub == "DROPS") ? Visibility.Visible : Visibility.Collapsed;

            StyleTabButton(_subStartupBtn, sub == "STARTUP");
            StyleTabButton(_subTasksBtn, sub == "TASKS");
            StyleTabButton(_subDropsBtn, sub == "DROPS");
        }

        private static void StyleTabButton(Button btn, bool active)
        {
            btn.Background = active ? ProcessActionHelper.MakeFrozenBrush("#2E2E37") : Brushes.Transparent;
            btn.Foreground = active ? ProcessActionHelper.MakeFrozenBrush("#F4F4F5") : ProcessActionHelper.MakeFrozenBrush("#A1A1AA");
        }

        private void SelectCategoryFilter(string cat)
        {
            _selectedCategory = cat;
            _activeSubMode = "FEED";
            SwitchMainTab("ACTIVITY");

            SetCardHighlight(_statAllCard, cat == "ALL", "#D5A449", "#2E2E36");
            SetCardHighlight(_statHiddenCard, cat == "HIDDEN", "#FBBF24", "#382E1E");
            SetCardHighlight(_statNetCard, cat == "NETWORK_DNS", "#34D399", "#1E3A34");
            SetCardHighlight(_statAppCard, cat == "APP_WIN", "#60A5FA", "#23354D");
            SetCardHighlight(_statPrivCard, cat == "PRIV_SYS", "#F87171", "#3D262A");

            UpdateCategorySubBarVisibility();
            if (_eventsView != null) _eventsView.Refresh();
        }

        private static void SetCardHighlight(Border card, bool active, string activeHex, string normalHex)
        {
            card.BorderBrush = ProcessActionHelper.MakeFrozenBrush(active ? activeHex : normalHex);
            card.BorderThickness = new Thickness(active ? 1.8 : 1.0);
            card.Background = ProcessActionHelper.MakeFrozenBrush(active ? "#282832" : "#222227");
        }

        private void SetupCollectionViews()
        {
            _eventsView = CollectionViewSource.GetDefaultView(_allEvents);
            _eventsView.Filter = FilterActivityEvent;
            _eventsListBox.ItemsSource = _eventsView;

            _securityView = CollectionViewSource.GetDefaultView(_securityAlerts);
            _securityView.Filter = FilterSecurityAlert;
            _securityListBox.ItemsSource = _securityView;

            _hiddenView = CollectionViewSource.GetDefaultView(_hiddenProcesses);
            _hiddenView.Filter = FilterHiddenProcess;
            _hiddenListBox.ItemsSource = _hiddenView;

            _connectionsView = CollectionViewSource.GetDefaultView(_connections);
            _connectionsView.Filter = FilterConnection;
            _connsListBox.ItemsSource = _connectionsView;

            _listeningView = CollectionViewSource.GetDefaultView(_listeningPorts);
            _listeningView.Filter = FilterListeningPort;
            _listenListBox.ItemsSource = _listeningView;

            _privacyView = CollectionViewSource.GetDefaultView(_privacyItems);
            _privacyView.Filter = FilterPrivacyItem;
            _privacyListBox.ItemsSource = _privacyView;

            _startupView = CollectionViewSource.GetDefaultView(_startupItems);
            _startupView.Filter = FilterStartupTaskItem;
            _startupListBox.ItemsSource = _startupView;

            _tasksView = CollectionViewSource.GetDefaultView(_runningTasks);
            _tasksView.Filter = FilterStartupTaskItem;
            _tasksListBox.ItemsSource = _tasksView;

            _dropsView = CollectionViewSource.GetDefaultView(_fileDrops);
            _dropsView.Filter = FilterStartupTaskItem;
            _dropsListBox.ItemsSource = _dropsView;
        }

        private void RefreshAllViews()
        {
            if (_eventsView != null) _eventsView.Refresh();
            if (_securityView != null) _securityView.Refresh();
            if (_hiddenView != null) _hiddenView.Refresh();
            if (_connectionsView != null) _connectionsView.Refresh();
            if (_listeningView != null) _listeningView.Refresh();
            if (_privacyView != null) _privacyView.Refresh();
            if (_startupView != null) _startupView.Refresh();
            if (_tasksView != null) _tasksView.Refresh();
            if (_dropsView != null) _dropsView.Refresh();
        }

        private bool FilterSecurityAlert(object obj)
        {
            ActivityEventItem item = obj as ActivityEventItem;
            if (item == null) return false;
            if (!_showReviewedSecurity && (item.Verdict == "SAFE" || item.Verdict == "TRUSTED"))
                return false;
            return MatchesSearch(item.Title, item.VerdictReason, item.Details, item.Badge, item.ProcessName, item.Publisher, item.CommandLine, item.ResolvedHost);
        }

        private bool MatchesSearch(params string[] fields)
        {
            if (string.IsNullOrEmpty(_searchQuery)) return true;
            string q = _searchQuery.ToLowerInvariant();
            foreach (string f in fields)
            {
                if (!string.IsNullOrEmpty(f) && f.ToLowerInvariant().Contains(q)) return true;
            }
            return false;
        }

        private bool FilterActivityEvent(object obj)
        {
            ActivityEventItem item = obj as ActivityEventItem;
            if (item == null) return false;

            if (!_settings.DeepHiddenMode && (item.Category == "HIDDEN" || item.Badge == "BG TELEMETRY"))
                return false;

            if (_selectedCategory != "ALL")
            {
                if (_selectedCategory == "HIDDEN" && item.Category != "HIDDEN") return false;
                if (_selectedCategory == "NETWORK_DNS" && item.Category != "NETWORK" && item.Category != "DNS") return false;
                if (_selectedCategory == "APP_WIN" && item.Category != "APP" && item.Category != "WINDOW") return false;
                if (_selectedCategory == "PRIV_SYS" && item.Category != "PRIVACY" && item.Category != "TASK" &&
                    item.Category != "SERVICE" && item.Category != "SECURITY" && item.Category != "SYSTEM")
                    return false;
            }

            return MatchesSearch(item.Title, item.Subtitle, item.Details, item.Badge, item.ProcessName, item.Publisher, item.CommandLine, item.ResolvedHost);
        }

        private bool FilterHiddenProcess(object obj)
        {
            HiddenProcessItem item = obj as HiddenProcessItem;
            if (item == null) return false;
            if (_onlyHiddenWithNet && item.ConnCount <= 0) return false;
            if (_hideMicrosoftHidden && item.IsMicrosoft) return false;
            return MatchesSearch(item.ProcessName, item.ServiceLabel, item.Role, item.Publisher, item.ParentName, item.CommandLine, item.Endpoints, item.Pid.ToString());
        }

        private bool FilterConnection(object obj)
        {
            NetworkConnectionItem item = obj as NetworkConnectionItem;
            if (item == null) return false;
            return MatchesSearch(item.DisplayProcess, item.EndpointLine, item.Publisher, item.ResolvedHost, item.PortMeaning, item.Pid.ToString());
        }

        private bool FilterListeningPort(object obj)
        {
            ListeningPortItem item = obj as ListeningPortItem;
            if (item == null) return false;
            return MatchesSearch(item.DisplayProcess, item.BindLine, item.Publisher, item.LocalPort.ToString(), item.Pid.ToString());
        }

        private bool FilterPrivacyItem(object obj)
        {
            PrivacyAccessItem item = obj as PrivacyAccessItem;
            if (item == null) return false;
            return MatchesSearch(item.Capability, item.AppName, item.AppPath, item.StatusBadge);
        }

        private bool FilterStartupTaskItem(object obj)
        {
            StartupTaskItem item = obj as StartupTaskItem;
            if (item == null) return false;
            return MatchesSearch(item.Kind, item.Name, item.Command, item.Publisher, item.Description);
        }

        private void OpenEventInspectorDialog(ActivityEventItem item)
        {
            if (item == null) return;
            EventInspectorDialog dlg = new EventInspectorDialog(
                this,
                item,
                procName => MuteProcess(procName),
                ev => ExportSingleEventPdf(ev),
                (procName, verdict) => SetProcessVerdict(procName, verdict));
            dlg.ShowDialog();
        }

        private void SetProcessVerdict(string processName, string verdict)
        {
            string key = ThreatAnalyzer.NormalizeProcessKey(processName);
            if (string.IsNullOrEmpty(key)) return;
            if (_settings.ProcessVerdicts == null)
                _settings.ProcessVerdicts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            _settings.ProcessVerdicts[key] = verdict;
            _settings.Save();

            foreach (ActivityEventItem ev in _allEvents)
            {
                if (ThreatAnalyzer.NormalizeProcessKey(ev.ProcessName) == key)
                {
                    ThreatAnalyzer.EvaluateEvent(ev, _settings);
                    if (!_securityAlerts.Contains(ev) && (ev.Verdict == "SUSPICIOUS" || ev.Verdict == "THREAT" || ev.Verdict == "TRUSTED"))
                        _securityAlerts.Add(ev);
                }
            }
            foreach (ActivityEventItem sec in _securityAlerts)
            {
                if (ThreatAnalyzer.NormalizeProcessKey(sec.ProcessName) == key)
                {
                    ThreatAnalyzer.EvaluateEvent(sec, _settings);
                }
            }
            if (_securityView != null) _securityView.Refresh();
            UpdateSecurityCounters();

            string label = verdict == "SAFE" ? "Trusted / Safe (no future alerts)" : (verdict == "THREAT" ? "Threat" : "Suspicious (Watch)");
            AddSyntheticEvent("SECURITY", "VERDICT SAVED",
                string.Format("Marked {0} as {1}", processName, label),
                "Remembered permanently across relaunches in settings.json",
                "Process Key: " + key + " -> " + verdict,
                verdict == "THREAT" ? "Warning" : "Success");
        }

        private void UpdateSecurityCounters()
        {
            int activeCount = 0;
            foreach (ActivityEventItem ev in _securityAlerts)
            {
                if (ev.Verdict == "SUSPICIOUS" || ev.Verdict == "THREAT") activeCount++;
            }
            if (_navSecurityBtn != null)
            {
                _navSecurityBtn.Content = string.Format("Security Alerts ({0})", activeCount);
                if (_activeMainTab != "SECURITY")
                {
                    _navSecurityBtn.Foreground = ProcessActionHelper.MakeFrozenBrush(activeCount > 0 ? "#FBBF24" : "#A1A1AA");
                }
            }
            if (_securityEmptyPanel != null)
            {
                bool anyVisible = _showReviewedSecurity ? (_securityAlerts.Count > 0) : (activeCount > 0);
                _securityEmptyPanel.Visibility = anyVisible ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void ConfigureAutoPauseResumeTimer()
        {
            if (_autoCycleTimer != null)
            {
                _autoCycleTimer.Stop();
                _autoCycleTimer = null;
            }
            if (!_settings.AutoPauseResumeEnabled)
            {
                if (_cycleStatusText != null) _cycleStatusText.Text = "";
                return;
            }

            int mins = _isPaused ? Math.Max(1, _settings.AutoPauseMinutes) : Math.Max(1, _settings.AutoRunMinutes);
            if (_cycleStatusText != null)
            {
                _cycleStatusText.Text = _isPaused
                    ? string.Format("•  Timeout Cycle: Paused ({0}m)", _settings.AutoPauseMinutes)
                    : string.Format("•  Timeout Cycle: {0}m on / {1}m off", _settings.AutoRunMinutes, _settings.AutoPauseMinutes);
            }
            _autoCycleTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(mins) };
            _autoCycleTimer.Tick += (s, e) =>
            {
                if (!_settings.AutoPauseResumeEnabled)
                {
                    if (_autoCycleTimer != null) _autoCycleTimer.Stop();
                    if (_cycleStatusText != null) _cycleStatusText.Text = "";
                    return;
                }
                bool nextPaused = !_isPaused;
                SetPauseState(nextPaused);
                AddSyntheticEvent("SYSTEM", nextPaused ? "AUTO PAUSED" : "AUTO RESUMED",
                    nextPaused
                        ? string.Format("Scheduled pause started (will resume in {0} min)", _settings.AutoPauseMinutes)
                        : string.Format("Scheduled monitoring resumed (next pause in {0} min)", _settings.AutoRunMinutes),
                    "Automatic Pause & Resume cycle from Settings -> Schedule & Display",
                    string.Format("Run: {0}m | Pause: {1}m", _settings.AutoRunMinutes, _settings.AutoPauseMinutes),
                    "Info");
                ConfigureAutoPauseResumeTimer();
            };
            _autoCycleTimer.Start();
        }

        private void ApplyDisplayAndScheduleSettings()
        {
            try
            {
                this.Opacity = Math.Max(0.75, Math.Min(1.0, _settings.WindowOpacityPercent / 100.0));
            }
            catch { }

            if (_vitalsBadgeBorder != null)
                _vitalsBadgeBorder.Visibility = _settings.ShowVitalsStrip ? Visibility.Visible : Visibility.Collapsed;

            if (_telemetrySchematicCanvas != null && _schematicColumn != null)
            {
                _telemetrySchematicCanvas.Visibility = _settings.ShowSchematicCanvas ? Visibility.Visible : Visibility.Collapsed;
                _schematicColumn.Width = _settings.ShowSchematicCanvas ? new GridLength(198) : new GridLength(0);
            }

            string accentHex = string.IsNullOrEmpty(_settings.AccentTheme) ? "#D5A449" : _settings.AccentTheme;
            try
            {
                Brush accentBrush = ProcessActionHelper.MakeFrozenBrush(accentHex);
                if (_versionBadgeText != null) _versionBadgeText.Foreground = accentBrush;
                if (_deepScanBtn != null) _deepScanBtn.Background = accentBrush;
                if (_statAllCard != null && _selectedCategory == "ALL") _statAllCard.BorderBrush = accentBrush;
            }
            catch { }

            foreach (ActivityEventItem ev in _allEvents)
            {
                ev.ShowVerdictPill = _settings.ShowVerdictPills;
                ev.IsCompact = _settings.CompactCards;
            }
            ConfigureAutoClearTimer();
        }

        private void ConfigureAutoClearTimer()
        {
            if (_autoClearTimer != null)
            {
                _autoClearTimer.Stop();
                _autoClearTimer = null;
            }
            if (_settings.AutoClearMinutes <= 0) return;

            _autoClearTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(Math.Max(1, _settings.AutoClearMinutes)) };
            _autoClearTimer.Tick += (s, e) =>
            {
                if (_settings.AutoClearMinutes <= 0)
                {
                    if (_autoClearTimer != null) _autoClearTimer.Stop();
                    return;
                }
                ClearLiveFeed();
            };
            _autoClearTimer.Start();
        }

        private bool IsInQuietHours()
        {
            if (!_settings.QuietHoursEnabled) return false;
            int hour = DateTime.Now.Hour;
            int start = _settings.QuietStartHour;
            int end = _settings.QuietEndHour;
            if (start == end) return false;
            if (start < end) return hour >= start && hour < end;
            return hour >= start || hour < end;
        }

        private void MuteProcess(string procName)
        {
            if (string.IsNullOrWhiteSpace(procName)) return;
            string clean = procName.Trim();
            if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);
            if (clean.Equals("AngelSystemLoggerPro", StringComparison.OrdinalIgnoreCase)) return;

            bool exists = false;
            foreach (string existing in _settings.ExcludedProcesses)
            {
                if (existing.Equals(clean, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
            }
            if (!exists)
            {
                _settings.ExcludedProcesses.Add(clean);
                _settings.Save();
                UpdateSettingsButtonLabel();
                AddSyntheticEvent("SYSTEM", "PROCESS MUTED",
                    string.Format("Muted {0}.exe from future live stream alerts", clean),
                    "You can unmute it anytime under Settings -> Muted Processes",
                    "Saved to settings.json", "Info");
            }
        }

        private void TriggerDeepScan()
        {
            _engineStatusText.Text = "Scanning...";
            _engineStatusDot.Fill = ProcessActionHelper.MakeFrozenBrush("#D5A449");
            try
            {
                File.WriteAllText(AppSettings.GetScanTriggerPath(), DateTime.UtcNow.Ticks.ToString());
            }
            catch { }
        }

        private void ClearLiveFeed()
        {
            _allEvents.Clear();
            _cntAll = _cntHidden = _cntNetworkDns = _cntAppWin = _cntPrivacySys = 0;
            UpdateCountersUI();
        }

        private void SetPauseState(bool paused)
        {
            _isPaused = paused;
            _liveModeBtn.Background = paused ? Brushes.Transparent : ProcessActionHelper.MakeFrozenBrush("#2E2E37");
            _liveModeBtn.Foreground = paused ? ProcessActionHelper.MakeFrozenBrush("#71717A") : ProcessActionHelper.MakeFrozenBrush("#F4F4F5");
            _pauseModeBtn.Background = paused ? ProcessActionHelper.MakeFrozenBrush("#2E2E37") : Brushes.Transparent;
            _pauseModeBtn.Foreground = paused ? ProcessActionHelper.MakeFrozenBrush("#F4F4F5") : ProcessActionHelper.MakeFrozenBrush("#71717A");

            _engineStatusText.Text = paused ? "Paused" : "Live";
            _engineStatusDot.Fill = ProcessActionHelper.MakeFrozenBrush(paused ? "#FBBF24" : "#34D399");
            if (_trayPauseMenu != null) _trayPauseMenu.Text = paused ? "Resume Monitoring" : "Pause Monitoring";
        }

        private void UpdateSettingsButtonLabel()
        {
            int mutedCount = Math.Max(0, _settings.ExcludedProcesses.Count - 2);
            _settingsBtn.Content = mutedCount > 0
                ? string.Format("⚙ Settings ({0})", mutedCount)
                : "⚙ Settings";
        }

        private Dictionary<string, bool> CaptureToggleSnapshot()
        {
            Dictionary<string, bool> snap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            foreach (PropertyInfo prop in typeof(AppSettings).GetProperties())
            {
                if (prop.PropertyType == typeof(bool) && prop.CanRead)
                {
                    try { snap[prop.Name] = (bool)prop.GetValue(_settings, null); } catch { }
                }
            }
            return snap;
        }

        private void OpenSettingsDialog()
        {
            Dictionary<string, bool> beforeToggles = CaptureToggleSnapshot();
            SettingsDialog dlg = new SettingsDialog(this, _settings, _exePath,
                () =>
                {
                    this.Topmost = _settings.AlwaysOnTop;
                    _ipMaskToggle.IsChecked = _settings.MaskIp;
                    _deepBgToggle.IsChecked = _settings.DeepHiddenMode;
                    _startupToggle.IsChecked = _settings.StartWithWindows;
                    ApplyIpMaskToCollections();
                    UpdateSettingsButtonLabel();
                    ConfigureAutoPauseResumeTimer();
                    ApplyDisplayAndScheduleSettings();

                    Dictionary<string, bool> afterToggles = CaptureToggleSnapshot();
                    List<string> turnedOn = new List<string>();
                    List<string> turnedOff = new List<string>();
                    foreach (KeyValuePair<string, bool> kv in afterToggles)
                    {
                        bool prev;
                        if (beforeToggles.TryGetValue(kv.Key, out prev) && prev != kv.Value)
                        {
                            string label = kv.Key.StartsWith("Log") ? kv.Key.Substring(3) : kv.Key;
                            if (kv.Value) turnedOn.Add(label);
                            else turnedOff.Add(label);
                        }
                    }
                    if (turnedOn.Count > 0 || turnedOff.Count > 0)
                    {
                        string badge = (turnedOn.Count > 0 && turnedOff.Count == 0) ? "SWITCH ON"
                            : (turnedOff.Count > 0 && turnedOn.Count == 0) ? "SWITCH OFF" : "SWITCHES UPDATED";
                        string title = string.Format("Logging Toggles Updated ({0} ON, {1} OFF)", turnedOn.Count, turnedOff.Count);
                        string sub = (turnedOn.Count > 0 ? "Turned ON: " + string.Join(", ", turnedOn.ToArray()) : "")
                            + (turnedOn.Count > 0 && turnedOff.Count > 0 ? "  |  " : "")
                            + (turnedOff.Count > 0 ? "Turned OFF: " + string.Join(", ", turnedOff.ToArray()) : "");
                        AddSyntheticEvent("SYSTEM", badge, title, sub, "Saved to settings.json", "Info");
                    }

                    foreach (ActivityEventItem ev in _allEvents) ThreatAnalyzer.EvaluateEvent(ev, _settings);
                    foreach (ActivityEventItem sec in _securityAlerts) ThreatAnalyzer.EvaluateEvent(sec, _settings);
                    if (_eventsView != null) _eventsView.Refresh();
                    if (_securityView != null) _securityView.Refresh();
                    UpdateSecurityCounters();
                },
                () => ExportFullReport(),
                () => ExportFullPdfReport(),
                () => ExportFullCsvReport(),
                () =>
                {
                    if (ProcessActionHelper.RestartAsAdministrator(_exePath))
                    {
                        _forceExit = true;
                        this.Close();
                    }
                },
                () => CheckForUpdates(true));
            dlg.ShowDialog();
        }

        private static string CsvEscape(string val)
        {
            if (string.IsNullOrEmpty(val)) return "\"\"";
            return "\"" + val.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }

        private void ExportFullCsvReport()
        {
            try
            {
                Microsoft.Win32.SaveFileDialog sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Save Activity Log as CSV (Excel)",
                    Filter = "CSV Spreadsheet (*.csv)|*.csv|All Files (*.*)|*.*",
                    DefaultExt = ".csv",
                    FileName = string.Format("AngelCoreActivity_{0:yyyy-MM-dd_HHmmss}.csv", DateTime.Now)
                };
                if (sfd.ShowDialog(this) != true) return;

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Timestamp,Category,Badge,Verdict,VerdictReason,Title,Subtitle,ProcessName,PID,Publisher,Endpoint,ProcessPath,CommandLine");
                foreach (ActivityEventItem ev in _allEvents)
                {
                    sb.AppendLine(string.Join(",", new[]
                    {
                        CsvEscape(ev.FullTime),
                        CsvEscape(ev.Category),
                        CsvEscape(ev.Badge),
                        CsvEscape(ev.Verdict),
                        CsvEscape(ev.VerdictReason),
                        CsvEscape(ev.Title),
                        CsvEscape(ev.Subtitle),
                        CsvEscape(ev.ProcessName),
                        ev.Pid.ToString(),
                        CsvEscape(ev.Publisher),
                        CsvEscape(ev.EndpointDisplay),
                        CsvEscape(ev.ProcessPath),
                        CsvEscape(IpPrivacyHelper.ApplyIpMask(ev.CommandLine, _settings.MaskIp))
                    }));
                }
                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                ProcessActionHelper.OpenFileLocation(sfd.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not export CSV:\n" + ex.Message, "CSV Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CheckForUpdates(bool showIfUpToDate)
        {
            UpdateService.CheckForUpdatesAsync(info =>
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (info != null && info.IsUpdateAvailable)
                    {
                        UpdateDialog updDlg = new UpdateDialog(this, info, _exePath, () =>
                        {
                            _forceExit = true;
                            this.Close();
                        });
                        updDlg.ShowDialog();
                    }
                    else if (showIfUpToDate)
                    {
                        if (info != null && !string.IsNullOrEmpty(info.ErrorMessage))
                        {
                            MessageBox.Show(this,
                                "Could not check GitHub for updates right now:\n" + info.ErrorMessage,
                                "Update Check", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else
                        {
                            MessageBox.Show(this,
                                string.Format("You are running the latest version of Angel Core Logger (v{0}).", UpdateService.CurrentVersion),
                                "Up to Date", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }));
            });
        }

        private void ExportSingleEventPdf(ActivityEventItem ev)
        {
            if (ev == null) return;
            try
            {
                Microsoft.Win32.SaveFileDialog sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Save Event X-Ray Report as PDF",
                    Filter = "PDF Document (*.pdf)|*.pdf|All Files (*.*)|*.*",
                    DefaultExt = ".pdf",
                    FileName = string.Format("AngelCoreEvent_{0:yyyy-MM-dd_HHmmss}.pdf", DateTime.Now)
                };
                if (sfd.ShowDialog(this) != true) return;

                PdfExporter.ExportSingleEvent(sfd.FileName, ev, UpdateService.CurrentVersion);
                ProcessActionHelper.OpenFileLocation(sfd.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not export event PDF:\n" + ex.Message, "PDF Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportFullPdfReport()
        {
            try
            {
                Microsoft.Win32.SaveFileDialog sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Save Styled System Snapshot as PDF",
                    Filter = "PDF Document (*.pdf)|*.pdf|All Files (*.*)|*.*",
                    DefaultExt = ".pdf",
                    FileName = string.Format("AngelCoreSnapshot_{0:yyyy-MM-dd_HHmmss}.pdf", DateTime.Now)
                };
                if (sfd.ShowDialog(this) != true) return;

                PdfExporter.ExportFullSnapshot(
                    sfd.FileName,
                    UpdateService.CurrentVersion,
                    _cntAll,
                    _cntHidden,
                    _cntNetworkDns,
                    _cntAppWin,
                    _cntPrivacySys,
                    _totalHiddenProcessCount,
                    _allEvents,
                    _connections,
                    _privacyItems,
                    _settings.MaskIp);

                ProcessActionHelper.OpenFileLocation(sfd.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not export PDF snapshot:\n" + ex.Message, "PDF Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportFullReport()
        {
            try
            {
                Microsoft.Win32.SaveFileDialog sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Save System Snapshot As",
                    Filter = "Text Report (*.txt)|*.txt|All Files (*.*)|*.*",
                    DefaultExt = ".txt",
                    FileName = string.Format("AngelCoreSnapshot_{0:yyyy-MM-dd_HHmmss}.txt", DateTime.Now)
                };
                if (sfd.ShowDialog(this) != true) return;
                string outFile = sfd.FileName;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("========================================================================");
                sb.AppendLine("  ANGEL CORE LOGGER v" + UpdateService.CurrentVersion + " - FULL LOCAL SYSTEM SNAPSHOT & EVENT REPORT");
                sb.AppendLine("  Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("========================================================================");
                sb.AppendLine();
                sb.AppendLine(string.Format("Summary: {0} Hidden BG Processes | {1} External Connections | {2} Listening Ports | {3} Startup Items | {4} Active Tasks",
                    _totalHiddenProcessCount, _connections.Count, _listeningPorts.Count, _startupItems.Count, _runningTasks.Count));
                sb.AppendLine();
                sb.AppendLine("--- RECENT ACTIVITY STREAM ---");
                foreach (ActivityEventItem ev in _allEvents)
                {
                    sb.AppendLine(string.Format("[{0}] [{1}] {2} ({3})", ev.FullTime, ev.Badge, ev.Title, ev.TrustText));
                    sb.AppendLine("    Why: " + ev.Subtitle);
                    if (!string.IsNullOrEmpty(ev.CommandLine)) sb.AppendLine("    Cmd: " + IpPrivacyHelper.ApplyIpMask(ev.CommandLine, _settings.MaskIp));
                }
                sb.AppendLine();
                sb.AppendLine("--- EXTERNAL NETWORK CONNECTIONS ---");
                foreach (NetworkConnectionItem nc in _connections)
                {
                    sb.AppendLine(string.Format("[{0}] {1} | {2}", nc.VisibilityTag, nc.DisplayProcess, nc.EndpointLine));
                }
                sb.AppendLine();
                sb.AppendLine("--- MICROPHONE / WEBCAM / LOCATION ACCESS ---");
                foreach (PrivacyAccessItem pi in _privacyItems)
                {
                    sb.AppendLine(string.Format("[{0}] {1} -> {2}", pi.StatusBadge, pi.AppName, pi.DetailsLine));
                }
                File.WriteAllText(outFile, sb.ToString(), Encoding.UTF8);
                ProcessActionHelper.OpenFileLocation(outFile);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not export report:\n" + ex.Message, "Export Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateDiskSpaceInfo()
        {
            try
            {
                string root = Path.GetPathRoot(_exePath) ?? "C:\\";
                DriveInfo di = new DriveInfo(root);
                double freeGb = di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                _diskFreeText.Text = string.Format("{0:0.0} GB free", freeGb);
            }
            catch
            {
                _diskFreeText.Text = "Local Disk Active";
            }
        }

        private void UpdateVitalsDisplay()
        {
            int cpu = SystemVitalsHelper.GetCpuLoadPercent();
            int ram = SystemVitalsHelper.GetMemoryLoadPercent();

            string batPart = "";
            try
            {
                WinForms.PowerStatus ps = WinForms.SystemInformation.PowerStatus;
                if (ps != null && ps.BatteryChargeStatus != WinForms.BatteryChargeStatus.NoSystemBattery && ps.BatteryLifePercent >= 0f && ps.BatteryLifePercent <= 1f)
                {
                    int pct = (int)Math.Round(ps.BatteryLifePercent * 100.0f);
                    bool plugged = ps.PowerLineStatus == WinForms.PowerLineStatus.Online;
                    batPart = string.Format("  •  Bat {0}%{1}", pct, plugged ? "+" : "");

                    if (_settings.AutoPauseOnLowBattery && !plugged && pct <= 15 && !_isPaused && !_lowBatteryAutoPaused)
                    {
                        _lowBatteryAutoPaused = true;
                        SetPauseState(true);
                        AddSyntheticEvent("SYSTEM", "LOW BATTERY PAUSE",
                            string.Format("Auto-paused logging because battery dropped to {0}% unplugged", pct),
                            "Monitoring will automatically resume once plugged in or manually resumed",
                            "Settings -> Schedule & Display -> Auto-pause on low battery", "Warning");
                    }
                    else if (_lowBatteryAutoPaused && (plugged || pct > 20))
                    {
                        _lowBatteryAutoPaused = false;
                        if (_isPaused) SetPauseState(false);
                    }
                }
            }
            catch { }

            string micState = "Idle";
            string camState = "Idle";
            string locState = "Idle";
            foreach (PrivacyAccessItem pi in _privacyItems)
            {
                if (pi.IsActive)
                {
                    if (pi.Capability == "Microphone") micState = "ACTIVE (" + pi.AppName + ")";
                    else if (pi.Capability == "Webcam") camState = "ACTIVE (" + pi.AppName + ")";
                    else if (pi.Capability == "Location") locState = "ACTIVE (" + pi.AppName + ")";
                }
            }

            _vitalsText.Text = string.Format("CPU {0}%  •  RAM {1}%{2}  •  Mic: {3}  •  Cam: {4}", cpu, ram, batPart, micState, camState);
            bool anySensorActive = (micState != "Idle" || camState != "Idle");
            _vitalsText.Foreground = ProcessActionHelper.MakeFrozenBrush(anySensorActive ? "#F87171" : "#A1A1AA");

            _micBannerText.Text = "Mic: " + micState;
            _micBannerText.Foreground = ProcessActionHelper.MakeFrozenBrush(micState == "Idle" ? "#34D399" : "#F87171");
            _camBannerText.Text = "Cam: " + camState;
            _camBannerText.Foreground = ProcessActionHelper.MakeFrozenBrush(camState == "Idle" ? "#34D399" : "#F87171");
            _locBannerText.Text = "Location: " + locState;
            _locBannerText.Foreground = ProcessActionHelper.MakeFrozenBrush(locState == "Idle" ? "#A1A1AA" : "#FBBF24");
        }

        private string EnsurePowerShellScriptPath()
        {
            string localPath = Path.Combine(_exeDir, "Start-LocalLogger.ps1");
            if (File.Exists(localPath)) return localPath;

            string extractedPath = Path.Combine(AppSettings.GetAppDataDir(), "Start-LocalLogger.ps1");
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("Start-LocalLogger.ps1"))
            {
                if (s != null)
                {
                    using (FileStream fs = new FileStream(extractedPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                    {
                        s.CopyTo(fs);
                    }
                }
            }
            return extractedPath;
        }

        private void StartPowerShellEngine()
        {
            try
            {
                string scriptPath = EnsurePowerShellScriptPath();
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = string.Format("-NoLogo -NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{0}\" -GuiStream", scriptPath),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    WorkingDirectory = _exeDir
                };
                psi.EnvironmentVariables["ANGEL_LOGGER_EXE_PATH"] = _exePath;
                psi.EnvironmentVariables["ANGEL_PARENT_PID"] = Process.GetCurrentProcess().Id.ToString();

                _psEngineProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
                _psEngineProcess.OutputDataReceived += OnPowerShellOutputReceived;
                _psEngineProcess.ErrorDataReceived += (s, errArgs) =>
                {
                    if (!string.IsNullOrWhiteSpace(errArgs.Data))
                    {
                        string errLine = errArgs.Data.Trim();
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            _engineStatusText.Text = "Engine Error";
                            _engineStatusDot.Fill = ProcessActionHelper.MakeFrozenBrush("#F87171");
                            AddSyntheticEvent("SECURITY", "ENGINE ERROR",
                                "PowerShell telemetry engine reported an error",
                                errLine, scriptPath, "Warning");
                        }));
                    }
                };
                _psEngineProcess.Start();
                _psJobObject = new ChildProcessJob();
                _psJobObject.AddProcess(_psEngineProcess);
                _psEngineProcess.BeginOutputReadLine();
                _psEngineProcess.BeginErrorReadLine();
            }
            catch (Exception ex)
            {
                AddSyntheticEvent("SECURITY", "ENGINE ERROR",
                    "Failed to start background PowerShell collector",
                    ex.Message, _exePath, "Warning");
            }
        }

        private void StopPowerShellEngine()
        {
            try
            {
                Process proc = _psEngineProcess;
                _psEngineProcess = null;
                if (proc != null)
                {
                    int pid = 0;
                    try { pid = proc.Id; } catch { }
                    try { if (!proc.HasExited) ChildProcessJob.KillProcessTree(pid); } catch { }
                    try { if (!proc.HasExited) proc.Kill(); } catch { }
                    try { proc.Dispose(); } catch { }
                }
            }
            catch { }

            try
            {
                ChildProcessJob job = _psJobObject;
                _psJobObject = null;
                if (job != null) job.Dispose();
            }
            catch { }
        }

        private void OnPowerShellOutputReceived(object sender, DataReceivedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Data)) return;
            string line = e.Data;

            if (line.StartsWith("ANGEL_EVENT|"))
            {
                Dictionary<string, object> dict = JsonHelper.DeserializeDict(line.Substring("ANGEL_EVENT|".Length));
                if (dict != null)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (_engineStatusText.Text == "Starting..." || _engineStatusText.Text == "Starting Engine...")
                            _engineStatusText.Text = "Live";
                        if (_isPaused) return;
                        IngestEventDict(dict);
                    }));
                }
            }
            else if (line.StartsWith("ANGEL_SNAPSHOT|"))
            {
                Dictionary<string, object> snap = JsonHelper.DeserializeDict(line.Substring("ANGEL_SNAPSHOT|".Length));
                if (snap != null)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _engineStatusText.Text = _isPaused ? "Paused" : "Live";
                        _engineStatusDot.Fill = ProcessActionHelper.MakeFrozenBrush(_isPaused ? "#FBBF24" : "#34D399");
                        IngestSnapshotDict(snap);
                    }));
                }
            }
        }

        private bool IsIgnoredByFileName(params string[] fields)
        {
            if (_settings.IgnoreFileNames == null) return false;
            foreach (string frag in _settings.IgnoreFileNames)
            {
                if (string.IsNullOrWhiteSpace(frag)) continue;
                foreach (string f in fields)
                {
                    if (!string.IsNullOrEmpty(f) && f.IndexOf(frag.Trim(), StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            return false;
        }

        private void IngestEventDict(Dictionary<string, object> d)
        {
            string ignPath = JsonHelper.GetStr(d, "processPath");
            string ignLeaf = "";
            try { ignLeaf = string.IsNullOrEmpty(ignPath) ? "" : Path.GetFileName(ignPath); } catch { ignLeaf = ignPath; }
            if (IsIgnoredByFileName(JsonHelper.GetStr(d, "processName"), ignLeaf, JsonHelper.GetStr(d, "title"), JsonHelper.GetStr(d, "subtitle")))
                return;

            string category = JsonHelper.GetStr(d, "category", "SYSTEM");
            string badge = JsonHelper.GetStr(d, "badge", "EVENT");
            string severity = JsonHelper.GetStr(d, "severity", "Info");
            string remoteIp = JsonHelper.GetStr(d, "remoteIp");
            string resolvedHost = JsonHelper.GetStr(d, "resolvedHost");

            if (string.IsNullOrEmpty(resolvedHost) && !string.IsNullOrEmpty(remoteIp))
            {
                resolvedHost = IpPrivacyHelper.GetCachedOrOrg(remoteIp);
            }

            Brush badgeBg, badgeFg, dotBrush;
            GetBadgeColors(category, severity, out badgeBg, out badgeFg, out dotBrush);
            bool isSigned = JsonHelper.GetBool(d, "isSigned", true);

            string timeFmt = _settings.Use12HourTime ? "hh:mm:ss tt" : "HH:mm:ss";
            string rawTime = JsonHelper.GetStr(d, "time", "");
            string displayTime = _settings.Use12HourTime || string.IsNullOrEmpty(rawTime)
                ? DateTime.Now.ToString(timeFmt)
                : rawTime;

            ActivityEventItem item = new ActivityEventItem
            {
                Time = displayTime,
                FullTime = JsonHelper.GetStr(d, "fullTime", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                Category = category,
                Badge = badge,
                RawTitle = JsonHelper.GetStr(d, "title"),
                RawSubtitle = JsonHelper.GetStr(d, "subtitle"),
                RawDetails = JsonHelper.GetStr(d, "details"),
                Severity = severity,
                Pid = JsonHelper.GetInt(d, "pid"),
                ProcessName = JsonHelper.GetStr(d, "processName"),
                ProcessPath = JsonHelper.GetStr(d, "processPath"),
                ParentChain = JsonHelper.GetStr(d, "parentChain"),
                CommandLine = JsonHelper.GetStr(d, "commandLine"),
                Publisher = JsonHelper.GetStr(d, "publisher"),
                IsSigned = isSigned,
                RemoteIp = remoteIp,
                RemotePort = JsonHelper.GetInt(d, "remotePort"),
                ResolvedHost = resolvedHost,
                MaskIp = _settings.MaskIp,
                ShowVerdictPill = _settings.ShowVerdictPills,
                IsCompact = _settings.CompactCards,
                BadgeBackground = badgeBg,
                BadgeForeground = badgeFg,
                DotBrush = dotBrush,
                TrustBrush = ProcessActionHelper.MakeFrozenBrush(isSigned ? "#34D399" : "#F87171")
            };

            if (!string.IsNullOrEmpty(remoteIp))
            {
                IpPrivacyHelper.ResolveHostAsync(remoteIp, host =>
                {
                    Dispatcher.BeginInvoke(new Action(() => { item.ResolvedHost = host; }));
                });
            }

            bool shouldNotify = ThreatAnalyzer.EvaluateEvent(item, _settings);
            InsertActivityItem(item);

            if (item.Verdict == "SUSPICIOUS" || item.Verdict == "THREAT" || item.Verdict == "TRUSTED")
            {
                _securityAlerts.Insert(0, item);
                if (_securityAlerts.Count > 250)
                    _securityAlerts.RemoveAt(_securityAlerts.Count - 1);
                UpdateSecurityCounters();
            }

            if (shouldNotify && _settings.EnableSecurityNotifications)
            {
                ShowSecurityNotification(item);
            }
        }

        private void ShowSecurityNotification(ActivityEventItem item)
        {
            if (item == null || _trayIcon == null) return;
            if (IsInQuietHours()) return;
            string procKey = ThreatAnalyzer.NormalizeProcessKey(item.ProcessName);
            if (string.IsNullOrEmpty(procKey)) procKey = item.Badge ?? "system";

            DateTime lastAlert;
            if (_lastSecurityAlertByProc.TryGetValue(procKey, out lastAlert) &&
                (DateTime.UtcNow - lastAlert).TotalSeconds < 60)
            {
                return;
            }
            _lastSecurityAlertByProc[procKey] = DateTime.UtcNow;

            string appLabel = string.IsNullOrEmpty(item.ProcessName) ? (item.Badge ?? "Unknown Process") : item.ProcessName;
            string title = item.Verdict == "THREAT" ? "Security: Threat Detected" : "Security: Suspicious Activity";
            string body = string.Format("{0}: {1} Open Angel Core Logger to investigate for further actions.",
                appLabel, item.VerdictReason);
            if (body.Length > 240) body = body.Substring(0, 237) + "...";

            bool autoDismiss = _settings.AutoDismissSecurityNotifications;
            WinForms.ToolTipIcon tipIcon = item.Verdict == "THREAT" ? WinForms.ToolTipIcon.Error : WinForms.ToolTipIcon.Warning;

            if (autoDismiss)
            {
                try { _trayIcon.ShowBalloonTip(5000, title, body, tipIcon); } catch { }
                return;
            }

            // Persistent Windows 10/11 Notification Center Toast (does NOT auto-dismiss)
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                bool toastSent = TrySendPersistentWindowsToast(title, body);
                if (!toastSent)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        try { _trayIcon.ShowBalloonTip(30000, title, body, tipIcon); } catch { }
                    }));
                }
            });
        }

        private static bool TrySendPersistentWindowsToast(string title, string body)
        {
            try
            {
                string escTitle = System.Security.SecurityElement.Escape(title ?? "Security Alert");
                string escBody = System.Security.SecurityElement.Escape(body ?? "");
                string uniqueTag = "acl" + (DateTime.UtcNow.Ticks % 1000000000L).ToString();

                string psScript =
                    "$ErrorActionPreference='Stop';" +
                    "[Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime] | Out-Null;" +
                    "[Windows.Data.Xml.Dom.XmlDocument, Windows.Data.Xml.Dom.XmlDocument, ContentType = WindowsRuntime] | Out-Null;" +
                    "$xml = New-Object Windows.Data.Xml.Dom.XmlDocument;" +
                    "$xml.LoadXml(\"<toast scenario='reminder'><visual><binding template='ToastGeneric'><text>" + escTitle + "</text><text>" + escBody + "</text></binding></visual></toast>\");" +
                    "$toast = New-Object Windows.UI.Notifications.ToastNotification $xml;" +
                    "$toast.Tag = '" + uniqueTag + "';" +
                    "$toast.Group = 'AngelCoreSecurity';" +
                    "$appId = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\\WindowsPowerShell\\v1.0\\powershell.exe';" +
                    "[Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($appId).Show($toast);";

                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoLogo -NoProfile -WindowStyle Hidden -EncodedCommand " + encoded,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p != null && p.WaitForExit(4500))
                    {
                        return p.ExitCode == 0;
                    }
                }
            }
            catch { }
            return false;
        }

        private void AddSyntheticEvent(string category, string badge, string title, string subtitle, string details, string severity)
        {
            Brush badgeBg, badgeFg, dotBrush;
            GetBadgeColors(category, severity, out badgeBg, out badgeFg, out dotBrush);
            ActivityEventItem item = new ActivityEventItem
            {
                Time = DateTime.Now.ToString(_settings.Use12HourTime ? "hh:mm:ss tt" : "HH:mm:ss"),
                FullTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Category = category,
                Badge = badge,
                RawTitle = title,
                RawSubtitle = subtitle,
                RawDetails = details,
                Severity = severity,
                Publisher = "Angel Core Logger",
                IsSigned = true,
                MaskIp = _settings.MaskIp,
                ShowVerdictPill = _settings.ShowVerdictPills,
                IsCompact = _settings.CompactCards,
                BadgeBackground = badgeBg,
                BadgeForeground = badgeFg,
                DotBrush = dotBrush,
                TrustBrush = ProcessActionHelper.MakeFrozenBrush("#34D399")
            };
            ThreatAnalyzer.ApplyVerdict(item, "SAFE", "Angel Core Logger system event.");
            InsertActivityItem(item);
        }

        private void InsertActivityItem(ActivityEventItem item)
        {
            _allEvents.Insert(0, item);
            int maxKeep = Math.Max(100, _settings.MaxEventsInMemory);
            while (_allEvents.Count > maxKeep)
            {
                _allEvents.RemoveAt(_allEvents.Count - 1);
            }

            _cntAll++;
            switch (item.Category)
            {
                case "HIDDEN": _cntHidden++; break;
                case "NETWORK":
                case "DNS": _cntNetworkDns++; break;
                case "APP":
                case "WINDOW": _cntAppWin++; break;
                default: _cntPrivacySys++; break;
            }
            UpdateCountersUI();
        }

        private void UpdateCountersUI()
        {
            _statAllText.Text = _cntAll.ToString();
            _statHiddenText.Text = _cntHidden.ToString();
            _statNetText.Text = _cntNetworkDns.ToString();
            _statAppText.Text = _cntAppWin.ToString();
            _statPrivText.Text = _cntPrivacySys.ToString();
            _emptyStatePanel.Visibility = (_allEvents.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
            _navActivityBtn.Content = string.Format("Live Feed ({0})", _cntAll);
        }

        private void IngestSnapshotDict(Dictionary<string, object> snap)
        {
            _totalHiddenProcessCount = JsonHelper.GetInt(snap, "hiddenCount");

            // 1. Hidden Processes
            _hiddenProcesses.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "hiddenProcesses"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                bool signed = JsonHelper.GetBool(row, "isSigned", true);
                bool isMs = JsonHelper.GetBool(row, "isMicrosoft", false);
                _hiddenProcesses.Add(new HiddenProcessItem
                {
                    Pid = JsonHelper.GetInt(row, "pid"),
                    ProcessName = JsonHelper.GetStr(row, "processName"),
                    ParentName = JsonHelper.GetStr(row, "parentName"),
                    ServiceLabel = JsonHelper.GetStr(row, "serviceLabel"),
                    Role = JsonHelper.GetStr(row, "role"),
                    Publisher = JsonHelper.GetStr(row, "publisher"),
                    IsSigned = signed,
                    IsMicrosoft = isMs,
                    MemoryMb = JsonHelper.GetDouble(row, "memoryMb"),
                    ConnCount = JsonHelper.GetInt(row, "connCount"),
                    RawEndpoints = JsonHelper.GetStr(row, "endpoints"),
                    ProcessPath = JsonHelper.GetStr(row, "processPath"),
                    CommandLine = JsonHelper.GetStr(row, "commandLine"),
                    MaskIp = _settings.MaskIp,
                    TrustBg = ProcessActionHelper.MakeFrozenBrush(signed ? (isMs ? "#162E28" : "#1B2A3E") : "#381E22"),
                    TrustFg = ProcessActionHelper.MakeFrozenBrush(signed ? (isMs ? "#34D399" : "#60A5FA") : "#F87171")
                });
            }
            _hiddenSummaryText.Text = string.Format("{0} total windowless background processes running (showing top {1} prioritized by network/trust/RAM)",
                _totalHiddenProcessCount, _hiddenProcesses.Count);
            if (_catSubHiddenProcsBtn != null)
                _catSubHiddenProcsBtn.Content = string.Format("Active Hidden Processes ({0})", _totalHiddenProcessCount);

            // 2. Network Connections
            _connections.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "connections"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                bool isHidden = JsonHelper.GetBool(row, "isHidden");
                string remoteIp = JsonHelper.GetStr(row, "remoteIp");
                string resolved = JsonHelper.GetStr(row, "resolvedHost");
                if (string.IsNullOrEmpty(resolved) && !string.IsNullOrEmpty(remoteIp))
                    resolved = IpPrivacyHelper.GetCachedOrOrg(remoteIp);

                NetworkConnectionItem nc = new NetworkConnectionItem
                {
                    Pid = JsonHelper.GetInt(row, "pid"),
                    ProcessName = JsonHelper.GetStr(row, "processName"),
                    ServiceLabel = JsonHelper.GetStr(row, "serviceLabel"),
                    RawLocalEndpoint = JsonHelper.GetStr(row, "localEndpoint"),
                    RawRemoteEndpoint = JsonHelper.GetStr(row, "remoteEndpoint"),
                    RemoteIp = remoteIp,
                    RemotePort = JsonHelper.GetInt(row, "remotePort"),
                    State = JsonHelper.GetStr(row, "state"),
                    PortMeaning = JsonHelper.GetStr(row, "portMeaning"),
                    IsHidden = isHidden,
                    Publisher = JsonHelper.GetStr(row, "publisher"),
                    IsSigned = JsonHelper.GetBool(row, "isSigned", true),
                    ProcessPath = JsonHelper.GetStr(row, "processPath"),
                    ResolvedHost = resolved,
                    MaskIp = _settings.MaskIp,
                    VisibilityBg = ProcessActionHelper.MakeFrozenBrush(isHidden ? "#332818" : "#1B2A3E"),
                    VisibilityFg = ProcessActionHelper.MakeFrozenBrush(isHidden ? "#FBBF24" : "#60A5FA")
                };
                _connections.Add(nc);

                if (!string.IsNullOrEmpty(remoteIp))
                {
                    NetworkConnectionItem captured = nc;
                    IpPrivacyHelper.ResolveHostAsync(remoteIp, host =>
                    {
                        Dispatcher.BeginInvoke(new Action(() => { captured.ResolvedHost = host; }));
                    });
                }
            }
            _subConnsBtn.Content = string.Format("Outbound ({0})", _connections.Count);

            // 3. Listening Ports
            _listeningPorts.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "listeningPorts"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                _listeningPorts.Add(new ListeningPortItem
                {
                    Pid = JsonHelper.GetInt(row, "pid"),
                    ProcessName = JsonHelper.GetStr(row, "processName"),
                    ServiceLabel = JsonHelper.GetStr(row, "serviceLabel"),
                    RawLocalAddress = JsonHelper.GetStr(row, "localAddress"),
                    LocalPort = JsonHelper.GetInt(row, "localPort"),
                    PortMeaning = JsonHelper.GetStr(row, "portMeaning"),
                    IsHidden = JsonHelper.GetBool(row, "isHidden"),
                    Publisher = JsonHelper.GetStr(row, "publisher"),
                    IsSigned = JsonHelper.GetBool(row, "isSigned", true),
                    ProcessPath = JsonHelper.GetStr(row, "processPath"),
                    MaskIp = _settings.MaskIp
                });
            }
            _subListenBtn.Content = string.Format("Listening Ports ({0})", _listeningPorts.Count);

            // 4. Privacy Access Items (Mic, Webcam, Location)
            _privacyItems.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "privacyItems"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                bool active = JsonHelper.GetBool(row, "isActive");
                string cap = JsonHelper.GetStr(row, "capability");
                string bgHex = active ? "#3D1C22" : (cap == "Microphone" ? "#1B2A3E" : (cap == "Webcam" ? "#2E1F38" : "#222834"));
                string fgHex = active ? "#F87171" : (cap == "Microphone" ? "#60A5FA" : (cap == "Webcam" ? "#C084FC" : "#A1A1AA"));

                _privacyItems.Add(new PrivacyAccessItem
                {
                    Capability = cap,
                    AppName = JsonHelper.GetStr(row, "appName"),
                    AppPath = JsonHelper.GetStr(row, "appPath"),
                    IsActive = active,
                    StartTime = JsonHelper.GetStr(row, "startTime"),
                    StopTime = JsonHelper.GetStr(row, "stopTime"),
                    Duration = JsonHelper.GetStr(row, "duration"),
                    BadgeBg = ProcessActionHelper.MakeFrozenBrush(bgHex),
                    BadgeFg = ProcessActionHelper.MakeFrozenBrush(fgHex)
                });
            }
            _subPrivacyBtn.Content = string.Format("Mic / Cam / Loc ({0})", _privacyItems.Count);
            if (_catSubOutBtn != null) _catSubOutBtn.Content = string.Format("Outbound Connections ({0})", _connections.Count);
            if (_catSubListenBtn != null) _catSubListenBtn.Content = string.Format("Listening Ports ({0})", _listeningPorts.Count);
            if (_catSubPrivacyBtn != null) _catSubPrivacyBtn.Content = string.Format("Mic / Cam / Loc ({0})", _privacyItems.Count);
            UpdateVitalsDisplay();

            // 5. Startup Items, Running Tasks, File Drops
            _startupItems.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "startupItems"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                bool signed = JsonHelper.GetBool(row, "isSigned", true);
                _startupItems.Add(new StartupTaskItem
                {
                    Kind = JsonHelper.GetStr(row, "kind"),
                    Name = JsonHelper.GetStr(row, "name"),
                    Command = JsonHelper.GetStr(row, "command"),
                    Publisher = JsonHelper.GetStr(row, "publisher"),
                    IsSigned = signed,
                    State = JsonHelper.GetStr(row, "state"),
                    Description = JsonHelper.GetStr(row, "description"),
                    KindBg = ProcessActionHelper.MakeFrozenBrush(signed ? "#162E28" : "#381E22"),
                    KindFg = ProcessActionHelper.MakeFrozenBrush(signed ? "#34D399" : "#F87171")
                });
            }
            _subStartupBtn.Content = string.Format("Startup Apps ({0})", _startupItems.Count);

            _runningTasks.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "runningTasks"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                _runningTasks.Add(new StartupTaskItem
                {
                    Kind = JsonHelper.GetStr(row, "kind"),
                    Name = JsonHelper.GetStr(row, "name"),
                    Command = JsonHelper.GetStr(row, "command"),
                    Publisher = JsonHelper.GetStr(row, "publisher"),
                    IsSigned = true,
                    State = JsonHelper.GetStr(row, "state"),
                    Description = JsonHelper.GetStr(row, "description")
                });
            }
            _subTasksBtn.Content = string.Format("Running Tasks ({0})", _runningTasks.Count);

            _fileDrops.Clear();
            foreach (object obj in JsonHelper.GetArray(snap, "fileDrops"))
            {
                Dictionary<string, object> row = obj as Dictionary<string, object>;
                if (row == null) continue;
                _fileDrops.Add(new StartupTaskItem
                {
                    Kind = "File Drop",
                    Name = JsonHelper.GetStr(row, "name"),
                    Command = JsonHelper.GetStr(row, "path"),
                    Publisher = "Detected at " + JsonHelper.GetStr(row, "time"),
                    IsSigned = false,
                    State = string.Format("{0:0.0} KB", JsonHelper.GetDouble(row, "sizeKb")),
                    Description = "New executable or script file created in Temp / Downloads during session"
                });
            }
            _subDropsBtn.Content = string.Format("Temp / Drops ({0})", _fileDrops.Count);
            if (_catSubStartupBtn != null) _catSubStartupBtn.Content = string.Format("Startup Apps ({0})", _startupItems.Count);
            if (_catSubTasksBtn != null) _catSubTasksBtn.Content = string.Format("Running Tasks ({0})", _runningTasks.Count);
            if (_catSubDropsBtn != null) _catSubDropsBtn.Content = string.Format("Temp / Drops ({0})", _fileDrops.Count);
        }

        private static void GetBadgeColors(string category, string severity, out Brush bg, out Brush fg, out Brush dot)
        {
            string bgHex = "#27272E", fgHex = "#E4E4E7", dotHex = "#A1A1AA";

            if (category == "PRIVACY" || severity == "Warning")
            {
                bgHex = "#3B1E24"; fgHex = "#F87171"; dotHex = "#EF4444";
            }
            else if (category == "HIDDEN" || severity == "Hidden")
            {
                bgHex = "#332818"; fgHex = "#FBBF24"; dotHex = "#F59E0B";
            }
            else if (category == "NETWORK")
            {
                bgHex = "#162E28"; fgHex = "#34D399"; dotHex = "#10B981";
            }
            else if (category == "DNS")
            {
                bgHex = "#2E1F38"; fgHex = "#C084FC"; dotHex = "#A855F7";
            }
            else if (category == "APP" || category == "WINDOW")
            {
                bgHex = "#1B2A3E"; fgHex = "#60A5FA"; dotHex = "#3B82F6";
            }
            else if (category == "TASK" || category == "SERVICE")
            {
                bgHex = "#29233B"; fgHex = "#A5B4FC"; dotHex = "#818CF8";
            }
            else if (category == "SECURITY" || severity == "Success")
            {
                bgHex = "#162E28"; fgHex = "#34D399"; dotHex = "#10B981";
            }

            bg = ProcessActionHelper.MakeFrozenBrush(bgHex);
            fg = ProcessActionHelper.MakeFrozenBrush(fgHex);
            dot = ProcessActionHelper.MakeFrozenBrush(dotHex);
        }
    }
}
