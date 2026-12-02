using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public class SettingsDialog : Window
    {
        private readonly AppSettings _settings;
        private readonly string _exePath;
        private readonly Action _onSettingsChanged;
        private readonly Action _onExportTextReport;
        private readonly Action _onExportPdfReport;
        private readonly Action _onRestartAdmin;
        private readonly Action _onCheckUpdates;

        // Tab buttons & panels
        private Button _tabModulesBtn, _tabGeneralBtn, _tabUpdatesBtn, _tabMutedBtn;
        private StackPanel _panelModules, _panelGeneral, _panelUpdates, _panelMuted;

        // Logging module checkboxes
        private CheckBox _chkLogHidden, _chkLogApps, _chkLogNetwork, _chkLogListening, _chkLogDns;
        private CheckBox _chkLogPrivacy, _chkLogTasks, _chkLogServices, _chkLogFileDrops, _chkLogStartup;

        // General & display controls
        private CheckBox _startWithWindowsCheck;
        private CheckBox _startMinCheck;
        private CheckBox _closeToTrayCheck;
        private CheckBox _alwaysOnTopCheck;
        private CheckBox _maskIpCheck;
        private CheckBox _deepHiddenCheck;
        private ComboBox _pollSpeedCombo;
        private ComboBox _maxEventsCombo;

        // Updates & export controls
        private CheckBox _autoCheckUpdatesCheck;

        // Muted processes controls
        private ListBox _excludedListBox;
        private TextBox _addProcBox;

        public SettingsDialog(Window owner, AppSettings settings, string exePath,
            Action onSettingsChanged, Action onExportTextReport, Action onExportPdfReport,
            Action onRestartAdmin, Action onCheckUpdates)
        {
            this.Owner = owner;
            _settings = settings;
            _exePath = exePath;
            _onSettingsChanged = onSettingsChanged;
            _onExportTextReport = onExportTextReport;
            _onExportPdfReport = onExportPdfReport;
            _onRestartAdmin = onRestartAdmin;
            _onCheckUpdates = onCheckUpdates;

            this.Title = "Angel Core Logger - Settings & Personalization";
            Rect wa = SystemParameters.WorkArea;
            this.Width = Math.Min(640, Math.Max(460, wa.Width - 40));
            this.Height = Math.Min(590, Math.Max(420, wa.Height - 40));
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.FontFamily = new FontFamily("Segoe UI");

            BuildLayout();
            PopulateFields();
            SwitchTab("MODULES");
        }

        private void BuildLayout()
        {
            string xaml = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        CornerRadius='10' Background='#1A1A1E' BorderBrush='#383844' BorderThickness='1.5' ClipToBounds='True'>
    <Border.Resources>
        <Style x:Key='DlgDarkBtn' TargetType='Button'>
            <Setter Property='Background' Value='#26262D'/>
            <Setter Property='Foreground' Value='#E4E4E7'/>
            <Setter Property='BorderBrush' Value='#383844'/>
            <Setter Property='FontSize' Value='12'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='12,6'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='Button'>
                        <Border x:Name='Bd' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='7' Padding='{TemplateBinding Padding}'>
                            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='Bd' Property='Background' Value='#303039'/>
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='DlgGoldBtn' TargetType='Button'>
            <Setter Property='Background' Value='#D5A449'/>
            <Setter Property='Foreground' Value='#161618'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='14,7'/>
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
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='DlgTabBtn' TargetType='Button'>
            <Setter Property='Background' Value='Transparent'/>
            <Setter Property='Foreground' Value='#A1A1AA'/>
            <Setter Property='FontSize' Value='12'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='12,6'/>
            <Setter Property='Margin' Value='0,0,4,0'/>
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
    </Border.Resources>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height='44'/>
            <RowDefinition Height='44'/>
            <RowDefinition Height='*'/>
            <RowDefinition Height='56'/>
        </Grid.RowDefinitions>

        <Border x:Name='DlgHeader' Grid.Row='0' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,0,0,1' Padding='16,0'>
            <Grid>
                <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                    <TextBlock Text='Settings &amp; Personalization' Foreground='#F4F4F5' FontSize='14' FontWeight='SemiBold' VerticalAlignment='Center'/>
                    <Border Background='#272730' BorderBrush='#383844' BorderThickness='1' CornerRadius='4' Padding='5,1' Margin='8,0,0,0' VerticalAlignment='Center'>
                        <TextBlock x:Name='VersionBadgeText' Text='v3.1.0' FontSize='10' FontWeight='Bold' Foreground='#D5A449'/>
                    </Border>
                </StackPanel>
                <Button x:Name='DlgCloseX' Content='✕' Width='32' Height='28' HorizontalAlignment='Right' VerticalAlignment='Center'
                        Background='Transparent' Foreground='#A1A1AA' BorderThickness='0' Cursor='Hand' FontSize='13'/>
            </Grid>
        </Border>

        <!-- Category Tabs -->
        <Border Grid.Row='1' Background='#1E1E24' BorderBrush='#2B2B34' BorderThickness='0,0,0,1' Padding='16,0'>
            <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                <Button x:Name='TabModulesBtn' Style='{StaticResource DlgTabBtn}' Content='Logging Modules'/>
                <Button x:Name='TabGeneralBtn' Style='{StaticResource DlgTabBtn}' Content='General &amp; Display'/>
                <Button x:Name='TabUpdatesBtn' Style='{StaticResource DlgTabBtn}' Content='Updates &amp; Export'/>
                <Button x:Name='TabMutedBtn' Style='{StaticResource DlgTabBtn}' Content='Muted Processes'/>
            </StackPanel>
        </Border>

        <ScrollViewer Grid.Row='2' VerticalScrollBarVisibility='Auto' Padding='18,14'>
            <StackPanel>
                <!-- TAB 1: LOGGING MODULES -->
                <StackPanel x:Name='PanelModules' Visibility='Visible'>
                    <TextBlock Text='CHOOSE WHAT TO LOG ON THIS COMPUTER' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,6'/>
                    <TextBlock Text='Turn any system feature on or off below. Disabled modules stop collecting immediately to save CPU and keep your feed focused.'
                               Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>

                    <StackPanel Orientation='Horizontal' Margin='0,0,0,12'>
                        <Button x:Name='PresetAllBtn' Style='{StaticResource DlgDarkBtn}' Content='Enable Everything' Margin='0,0,8,0'/>
                        <Button x:Name='PresetPrivacyBtn' Style='{StaticResource DlgDarkBtn}' Content='Privacy &amp; Network Only' Margin='0,0,8,0'/>
                        <Button x:Name='PresetMinimalBtn' Style='{StaticResource DlgDarkBtn}' Content='Minimal (Apps &amp; Security)'/>
                    </StackPanel>

                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,12'>
                        <StackPanel>
                            <TextBlock Text='PROCESSES &amp; WINDOWS' Foreground='#D5A449' FontSize='10' FontWeight='Bold' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogHidden' Content='Hidden Background Processes &amp; Silent Scripts (svchost, PowerShell, cmd, helpers)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogApps' Content='Visible Desktop Apps &amp; Active Window / Browser Tab Changes'
                                      Foreground='#E4E4E7' FontSize='12.5'/>
                        </StackPanel>
                    </Border>

                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,12'>
                        <StackPanel>
                            <TextBlock Text='NETWORK &amp; DNS TELEMETRY' Foreground='#34D399' FontSize='10' FontWeight='Bold' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogNetwork' Content='Outbound External Network Connections (TCP sockets &amp; remote endpoints)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogListening' Content='Newly Opened Local Listening Ports'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogDns' Content='DNS Lookups &amp; Background Telemetry Domains'
                                      Foreground='#E4E4E7' FontSize='12.5'/>
                        </StackPanel>
                    </Border>

                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12'>
                        <StackPanel>
                            <TextBlock Text='HARDWARE PRIVACY, PERSISTENCE &amp; OS INTERNALS' Foreground='#F87171' FontSize='10' FontWeight='Bold' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogPrivacy' Content='Microphone, Webcam &amp; Location Hardware Access (Windows ConsentStore)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogTasks' Content='Windows Scheduled Tasks (Silent background task triggers)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogServices' Content='Windows Service Start / Stop State Transitions'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogFileDrops' Content='Executable &amp; Script File Drops in Temp / Downloads (.exe, .dll, .ps1, .msi)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ChkLogStartup' Content='Windows Startup / Registry Persistence Additions (HKCU Run / RunOnce)'
                                      Foreground='#E4E4E7' FontSize='12.5'/>
                        </StackPanel>
                    </Border>
                </StackPanel>

                <!-- TAB 2: GENERAL & DISPLAY -->
                <StackPanel x:Name='PanelGeneral' Visibility='Collapsed'>
                    <TextBlock Text='BEHAVIOR, TRAY &amp; PRIVACY' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='In-Memory Privacy: Activity stays strictly in RAM and zero automatic log files are written to disk.'
                                       Foreground='#34D399' FontSize='11.5' TextWrapping='Wrap' Margin='0,0,0,10'/>
                            <CheckBox x:Name='StartWithWindowsCheck' Content='Launch Angel Core Logger automatically when Windows starts'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,9'/>
                            <CheckBox x:Name='StartMinCheck' Content='Start minimized to System Tray when Windows boots'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,9'/>
                            <CheckBox x:Name='CloseToTrayCheck' Content='Keep running in System Tray when clicking Close (✕)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,9'/>
                            <CheckBox x:Name='AlwaysOnTopCheck' Content='Keep main window Always on Top of other windows'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,9'/>
                            <CheckBox x:Name='MaskIpCheck' Content='Mask IP addresses (###.###.###.###) across views and exports'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,9'/>
                            <CheckBox x:Name='DeepHiddenCheck' Content='Enable Deep Hidden Mode (master switch for silent background telemetry)'
                                      Foreground='#E4E4E7' FontSize='12.5'/>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='PERFORMANCE &amp; MEMORY BUFFER' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12'>
                        <Grid>
                            <Grid.RowDefinitions>
                                <RowDefinition Height='Auto'/>
                                <RowDefinition Height='10'/>
                                <RowDefinition Height='Auto'/>
                            </Grid.RowDefinitions>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='210'/>
                            </Grid.ColumnDefinitions>

                            <StackPanel Grid.Row='0' Grid.Column='0' VerticalAlignment='Center'>
                                <TextBlock Text='Engine Polling Speed' Foreground='#F4F4F5' FontSize='12.5' FontWeight='SemiBold'/>
                                <TextBlock Text='Lower interval catches ultra-short spawns; higher saves CPU.' Foreground='#A1A1AA' FontSize='11'/>
                            </StackPanel>
                            <ComboBox x:Name='PollSpeedCombo' Grid.Row='0' Grid.Column='1' Height='30' VerticalAlignment='Center' FontSize='12'>
                                <ComboBoxItem Content='Fast (500 ms)' Tag='500'/>
                                <ComboBoxItem Content='Balanced (900 ms)' Tag='900'/>
                                <ComboBoxItem Content='Eco / Low CPU (2000 ms)' Tag='2000'/>
                            </ComboBox>

                            <StackPanel Grid.Row='2' Grid.Column='0' VerticalAlignment='Center'>
                                <TextBlock Text='In-Memory Event Buffer Limit' Foreground='#F4F4F5' FontSize='12.5' FontWeight='SemiBold'/>
                                <TextBlock Text='Maximum live feed cards retained in RAM.' Foreground='#A1A1AA' FontSize='11'/>
                            </StackPanel>
                            <ComboBox x:Name='MaxEventsCombo' Grid.Row='2' Grid.Column='1' Height='30' VerticalAlignment='Center' FontSize='12'>
                                <ComboBoxItem Content='500 events' Tag='500'/>
                                <ComboBoxItem Content='800 events (Default)' Tag='800'/>
                                <ComboBoxItem Content='1500 events' Tag='1500'/>
                                <ComboBoxItem Content='3000 events' Tag='3000'/>
                            </ComboBox>
                        </Grid>
                    </Border>
                </StackPanel>

                <!-- TAB 3: UPDATES & EXPORT -->
                <StackPanel x:Name='PanelUpdates' Visibility='Collapsed'>
                    <TextBlock Text='GITHUB AUTO-UPDATES' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <CheckBox x:Name='AutoCheckUpdatesCheck' Content='Automatically check GitHub for newer versions when Angel Core Logger opens'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,10'/>
                            <StackPanel Orientation='Horizontal'>
                                <Button x:Name='CheckUpdatesBtn' Style='{StaticResource DlgGoldBtn}' Content='Check for Updates Now'/>
                            </StackPanel>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='EXPORT SNAPSHOTS' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='Save the current live activity stream, network connections, and hardware privacy report on demand:'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>
                            <StackPanel Orientation='Horizontal'>
                                <Button x:Name='ExportPdfBtn' Style='{StaticResource DlgGoldBtn}' Content='Save Styled PDF (.pdf)' Margin='0,0,10,0'/>
                                <Button x:Name='ExportTxtBtn' Style='{StaticResource DlgDarkBtn}' Content='Save Plain Text (.txt)'/>
                            </StackPanel>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='PRIVILEGES &amp; RESET' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12'>
                        <StackPanel>
                            <TextBlock x:Name='PrivilegeDesc' Text='Running in Standard Mode. Elevate as Administrator to reveal protected system command lines.'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>
                            <StackPanel Orientation='Horizontal'>
                                <Button x:Name='ElevateBtn' Style='{StaticResource DlgDarkBtn}' Content='Restart as Administrator' Margin='0,0,10,0'/>
                                <Button x:Name='ResetDefaultsBtn' Style='{StaticResource DlgDarkBtn}' Content='Reset Settings to Defaults' Foreground='#F87171'/>
                            </StackPanel>
                        </StackPanel>
                    </Border>
                </StackPanel>

                <!-- TAB 4: MUTED PROCESSES -->
                <StackPanel x:Name='PanelMuted' Visibility='Collapsed'>
                    <TextBlock Text='MUTED / EXCLUDED PROCESSES' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12'>
                        <StackPanel>
                            <TextBlock Text='Processes listed here are ignored by the live stream so trusted noisy helpers stay quiet:'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,8'/>
                            <Grid Margin='0,0,0,8'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='Auto'/>
                                </Grid.ColumnDefinitions>
                                <Border Background='#151518' BorderBrush='#303038' BorderThickness='1' CornerRadius='6' Height='32'>
                                    <TextBox x:Name='AddProcBox' Background='Transparent' Foreground='#F4F4F5' CaretBrush='#D5A449'
                                             BorderThickness='0' Padding='10,0' VerticalContentAlignment='Center' FontSize='12.5'
                                             ToolTip='Enter process name (e.g. conhost)'/>
                                </Border>
                                <Button x:Name='AddProcBtn' Grid.Column='1' Style='{StaticResource DlgDarkBtn}' Content='+ Add' Margin='8,0,0,0' Padding='12,5'/>
                            </Grid>
                            <ListBox x:Name='ExcludedListBox' Height='210' Background='#151518' Foreground='#E4E4E7' BorderBrush='#2E2E36' BorderThickness='1'
                                     FontFamily='Consolas' FontSize='12'/>
                            <Button x:Name='RemoveProcBtn' Style='{StaticResource DlgDarkBtn}' Content='Unmute Selected Process' HorizontalAlignment='Left' Margin='0,8,0,0'/>
                        </StackPanel>
                    </Border>
                </StackPanel>
            </StackPanel>
        </ScrollViewer>

        <Border Grid.Row='3' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,1,0,0' Padding='18,0'>
            <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                <Button x:Name='CancelBtn' Style='{StaticResource DlgDarkBtn}' Content='Cancel' Margin='0,0,10,0'/>
                <Button x:Name='SaveBtn' Style='{StaticResource DlgGoldBtn}' Content='Save Settings'/>
            </StackPanel>
        </Border>
    </Grid>
</Border>";

            Border root = (Border)XamlReader.Parse(xaml);
            this.Content = root;

            Border hdr = (Border)root.FindName("DlgHeader");
            hdr.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };

            ((TextBlock)root.FindName("VersionBadgeText")).Text = "v" + UpdateService.CurrentVersion;
            ((Button)root.FindName("DlgCloseX")).Click += (s, e) => this.Close();

            // Tabs
            _tabModulesBtn = (Button)root.FindName("TabModulesBtn");
            _tabGeneralBtn = (Button)root.FindName("TabGeneralBtn");
            _tabUpdatesBtn = (Button)root.FindName("TabUpdatesBtn");
            _tabMutedBtn = (Button)root.FindName("TabMutedBtn");

            _panelModules = (StackPanel)root.FindName("PanelModules");
            _panelGeneral = (StackPanel)root.FindName("PanelGeneral");
            _panelUpdates = (StackPanel)root.FindName("PanelUpdates");
            _panelMuted = (StackPanel)root.FindName("PanelMuted");

            _tabModulesBtn.Click += (s, e) => SwitchTab("MODULES");
            _tabGeneralBtn.Click += (s, e) => SwitchTab("GENERAL");
            _tabUpdatesBtn.Click += (s, e) => SwitchTab("UPDATES");
            _tabMutedBtn.Click += (s, e) => SwitchTab("MUTED");

            // Module checkboxes & presets
            _chkLogHidden = (CheckBox)root.FindName("ChkLogHidden");
            _chkLogApps = (CheckBox)root.FindName("ChkLogApps");
            _chkLogNetwork = (CheckBox)root.FindName("ChkLogNetwork");
            _chkLogListening = (CheckBox)root.FindName("ChkLogListening");
            _chkLogDns = (CheckBox)root.FindName("ChkLogDns");
            _chkLogPrivacy = (CheckBox)root.FindName("ChkLogPrivacy");
            _chkLogTasks = (CheckBox)root.FindName("ChkLogTasks");
            _chkLogServices = (CheckBox)root.FindName("ChkLogServices");
            _chkLogFileDrops = (CheckBox)root.FindName("ChkLogFileDrops");
            _chkLogStartup = (CheckBox)root.FindName("ChkLogStartup");

            ((Button)root.FindName("PresetAllBtn")).Click += (s, e) => SetModulePreset(true, true, true, true, true, true, true, true, true, true);
            ((Button)root.FindName("PresetPrivacyBtn")).Click += (s, e) => SetModulePreset(false, false, true, true, true, true, false, false, true, true);
            ((Button)root.FindName("PresetMinimalBtn")).Click += (s, e) => SetModulePreset(false, true, false, false, false, true, false, false, true, true);

            // General controls
            _startWithWindowsCheck = (CheckBox)root.FindName("StartWithWindowsCheck");
            _startMinCheck = (CheckBox)root.FindName("StartMinCheck");
            _closeToTrayCheck = (CheckBox)root.FindName("CloseToTrayCheck");
            _alwaysOnTopCheck = (CheckBox)root.FindName("AlwaysOnTopCheck");
            _maskIpCheck = (CheckBox)root.FindName("MaskIpCheck");
            _deepHiddenCheck = (CheckBox)root.FindName("DeepHiddenCheck");
            _pollSpeedCombo = (ComboBox)root.FindName("PollSpeedCombo");
            _maxEventsCombo = (ComboBox)root.FindName("MaxEventsCombo");

            // Updates & Export controls
            _autoCheckUpdatesCheck = (CheckBox)root.FindName("AutoCheckUpdatesCheck");
            ((Button)root.FindName("CheckUpdatesBtn")).Click += (s, e) =>
            {
                if (_onCheckUpdates != null) _onCheckUpdates();
            };
            ((Button)root.FindName("ExportPdfBtn")).Click += (s, e) =>
            {
                if (_onExportPdfReport != null) _onExportPdfReport();
            };
            ((Button)root.FindName("ExportTxtBtn")).Click += (s, e) =>
            {
                if (_onExportTextReport != null) _onExportTextReport();
            };

            TextBlock privDesc = (TextBlock)root.FindName("PrivilegeDesc");
            Button elevateBtn = (Button)root.FindName("ElevateBtn");
            if (ProcessActionHelper.IsAdministrator())
            {
                privDesc.Text = "Already running with Administrator privileges. Full protected command lines are visible.";
                elevateBtn.IsEnabled = false;
                elevateBtn.Opacity = 0.5;
            }
            elevateBtn.Click += (s, e) =>
            {
                if (_onRestartAdmin != null) _onRestartAdmin();
            };

            ((Button)root.FindName("ResetDefaultsBtn")).Click += (s, e) =>
            {
                MessageBoxResult res = MessageBox.Show(this,
                    "Reset all logging modules, display preferences, and muted processes to defaults?",
                    "Reset Settings", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    _settings.ApplyDefaults();
                    PopulateFields();
                }
            };

            // Muted processes
            _excludedListBox = (ListBox)root.FindName("ExcludedListBox");
            _addProcBox = (TextBox)root.FindName("AddProcBox");
            ((Button)root.FindName("AddProcBtn")).Click += (s, e) =>
            {
                string val = (_addProcBox.Text ?? "").Trim();
                if (val.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    val = val.Substring(0, val.Length - 4);
                if (!string.IsNullOrEmpty(val) && !_excludedListBox.Items.Contains(val))
                {
                    _excludedListBox.Items.Add(val);
                    _addProcBox.Text = "";
                }
            };

            ((Button)root.FindName("RemoveProcBtn")).Click += (s, e) =>
            {
                if (_excludedListBox.SelectedItem != null)
                {
                    string sel = _excludedListBox.SelectedItem.ToString();
                    if (sel.Equals("AngelSystemLoggerPro", StringComparison.OrdinalIgnoreCase) ||
                        sel.Equals("Start-LocalLogger", StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show(this, "Angel Core Logger keeps itself excluded to avoid feedback loops.", "Required Exclusion", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }
                    _excludedListBox.Items.Remove(sel);
                }
            };

            ((Button)root.FindName("CancelBtn")).Click += (s, e) => this.Close();
            ((Button)root.FindName("SaveBtn")).Click += (s, e) => SaveAndClose();
        }

        private void SwitchTab(string tab)
        {
            _panelModules.Visibility = (tab == "MODULES") ? Visibility.Visible : Visibility.Collapsed;
            _panelGeneral.Visibility = (tab == "GENERAL") ? Visibility.Visible : Visibility.Collapsed;
            _panelUpdates.Visibility = (tab == "UPDATES") ? Visibility.Visible : Visibility.Collapsed;
            _panelMuted.Visibility = (tab == "MUTED") ? Visibility.Visible : Visibility.Collapsed;

            StyleTab(_tabModulesBtn, tab == "MODULES");
            StyleTab(_tabGeneralBtn, tab == "GENERAL");
            StyleTab(_tabUpdatesBtn, tab == "UPDATES");
            StyleTab(_tabMutedBtn, tab == "MUTED");
        }

        private static void StyleTab(Button btn, bool active)
        {
            btn.Background = active ? ProcessActionHelper.MakeFrozenBrush("#2E2E37") : Brushes.Transparent;
            btn.Foreground = active ? ProcessActionHelper.MakeFrozenBrush("#F4F4F5") : ProcessActionHelper.MakeFrozenBrush("#A1A1AA");
        }

        private void SetModulePreset(bool hidden, bool apps, bool net, bool listen, bool dns,
            bool privacy, bool tasks, bool services, bool fileDrops, bool startup)
        {
            _chkLogHidden.IsChecked = hidden;
            _chkLogApps.IsChecked = apps;
            _chkLogNetwork.IsChecked = net;
            _chkLogListening.IsChecked = listen;
            _chkLogDns.IsChecked = dns;
            _chkLogPrivacy.IsChecked = privacy;
            _chkLogTasks.IsChecked = tasks;
            _chkLogServices.IsChecked = services;
            _chkLogFileDrops.IsChecked = fileDrops;
            _chkLogStartup.IsChecked = startup;
        }

        private void PopulateFields()
        {
            _chkLogHidden.IsChecked = _settings.LogHiddenProcesses;
            _chkLogApps.IsChecked = _settings.LogAppsAndWindows;
            _chkLogNetwork.IsChecked = _settings.LogNetworkConnections;
            _chkLogListening.IsChecked = _settings.LogListeningPorts;
            _chkLogDns.IsChecked = _settings.LogDnsLookups;
            _chkLogPrivacy.IsChecked = _settings.LogHardwarePrivacy;
            _chkLogTasks.IsChecked = _settings.LogScheduledTasks;
            _chkLogServices.IsChecked = _settings.LogWindowsServices;
            _chkLogFileDrops.IsChecked = _settings.LogFileDrops;
            _chkLogStartup.IsChecked = _settings.LogStartupChanges;

            _startWithWindowsCheck.IsChecked = StartupManager.IsRegisteredInStartup();
            _startMinCheck.IsChecked = _settings.StartMinimizedToTray;
            _closeToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
            _alwaysOnTopCheck.IsChecked = _settings.AlwaysOnTop;
            _maskIpCheck.IsChecked = _settings.MaskIp;
            _deepHiddenCheck.IsChecked = _settings.DeepHiddenMode;
            _autoCheckUpdatesCheck.IsChecked = _settings.AutoCheckUpdates;

            SelectComboByTag(_pollSpeedCombo, _settings.PollIntervalMs.ToString(), 1);
            SelectComboByTag(_maxEventsCombo, _settings.MaxEventsInMemory.ToString(), 1);

            _excludedListBox.Items.Clear();
            foreach (string proc in _settings.ExcludedProcesses)
            {
                _excludedListBox.Items.Add(proc);
            }
        }

        private static void SelectComboByTag(ComboBox combo, string tagVal, int fallbackIndex)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                ComboBoxItem item = combo.Items[i] as ComboBoxItem;
                if (item != null && Convert.ToString(item.Tag) == tagVal)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            combo.SelectedIndex = fallbackIndex;
        }

        private static int ReadComboTagInt(ComboBox combo, int fallback)
        {
            ComboBoxItem item = combo.SelectedItem as ComboBoxItem;
            int val;
            if (item != null && int.TryParse(Convert.ToString(item.Tag), out val))
                return val;
            return fallback;
        }

        private void SaveAndClose()
        {
            _settings.LogHiddenProcesses = _chkLogHidden.IsChecked == true;
            _settings.LogAppsAndWindows = _chkLogApps.IsChecked == true;
            _settings.LogNetworkConnections = _chkLogNetwork.IsChecked == true;
            _settings.LogListeningPorts = _chkLogListening.IsChecked == true;
            _settings.LogDnsLookups = _chkLogDns.IsChecked == true;
            _settings.LogHardwarePrivacy = _chkLogPrivacy.IsChecked == true;
            _settings.LogScheduledTasks = _chkLogTasks.IsChecked == true;
            _settings.LogWindowsServices = _chkLogServices.IsChecked == true;
            _settings.LogFileDrops = _chkLogFileDrops.IsChecked == true;
            _settings.LogStartupChanges = _chkLogStartup.IsChecked == true;

            _settings.StartMinimizedToTray = _startMinCheck.IsChecked == true;
            _settings.MinimizeToTrayOnClose = _closeToTrayCheck.IsChecked == true;
            _settings.AlwaysOnTop = _alwaysOnTopCheck.IsChecked == true;
            _settings.MaskIp = _maskIpCheck.IsChecked == true;
            _settings.DeepHiddenMode = _deepHiddenCheck.IsChecked == true;
            _settings.AutoCheckUpdates = _autoCheckUpdatesCheck.IsChecked == true;
            _settings.PollIntervalMs = ReadComboTagInt(_pollSpeedCombo, 900);
            _settings.MaxEventsInMemory = ReadComboTagInt(_maxEventsCombo, 800);

            List<string> updated = new List<string>();
            foreach (object item in _excludedListBox.Items)
            {
                updated.Add(item.ToString());
            }
            _settings.ExcludedProcesses = updated;
            _settings.Save();

            bool enableStartup = _startWithWindowsCheck.IsChecked == true;
            StartupManager.SetStartupRegistry(_exePath, enableStartup, _settings.StartMinimizedToTray);

            if (_onSettingsChanged != null) _onSettingsChanged();
            this.Close();
        }
    }
}
