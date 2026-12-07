using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        private readonly Action _onExportCsvReport;
        private readonly Action _onRestartAdmin;
        private readonly Action _onCheckUpdates;

        // Tab buttons & panels
        private Button _tabModulesBtn, _tabGeneralBtn, _tabUpdatesBtn, _tabMutedBtn;
        private StackPanel _panelModules, _panelGeneral, _panelUpdates, _panelMuted;

        // Pull-down multi-select modules controls
        private ToggleButton _modulesDropdownBtn;
        private TextBlock _modulesSummaryText;
        private Border _modulesDropdownPanel;
        private TextBox _modulesFilterBox;
        private CheckBox _chkLogHidden, _chkLogApps, _chkLogNetwork, _chkLogListening, _chkLogDns;
        private CheckBox _chkLogPrivacy, _chkLogTasks, _chkLogServices, _chkLogFileDrops, _chkLogStartup;
        private CheckBox _chkLogBattery, _chkLogNotifications;
        private CheckBox _chkLogUsb, _chkLogAudioBt, _chkLogWifi, _chkLogClipboard;
        private CheckBox _chkLogUserFiles, _chkLogInstalledApps, _chkLogWinUpdates, _chkLogDisplay;
        private CheckBox _chkLogFirewall, _chkLogDefender, _chkLogPowerSleep, _chkLogDrives, _chkLogPrinters, _chkLogDownloads;
        private CheckBox[] _allModuleChecks;

        // Alternate battery & auto-pause/resume schedule + security notifications
        private ComboBox _batteryIntervalCombo;
        private CheckBox _autoPauseResumeCheck;
        private ComboBox _autoRunMinCombo;
        private ComboBox _autoPauseMinCombo;
        private CheckBox _enableSecurityNotifCheck;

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

        // Muted processes & remembered verdicts controls
        private ListBox _excludedListBox;
        private TextBox _addProcBox;
        private ListBox _verdictsListBox;

        public SettingsDialog(Window owner, AppSettings settings, string exePath,
            Action onSettingsChanged, Action onExportTextReport, Action onExportPdfReport,
            Action onExportCsvReport, Action onRestartAdmin, Action onCheckUpdates)
        {
            this.Owner = owner;
            _settings = settings;
            _exePath = exePath;
            _onSettingsChanged = onSettingsChanged;
            _onExportTextReport = onExportTextReport;
            _onExportPdfReport = onExportPdfReport;
            _onExportCsvReport = onExportCsvReport;
            _onRestartAdmin = onRestartAdmin;
            _onCheckUpdates = onCheckUpdates;

            this.Title = "Angel Core Logger - Settings & Personalization";
            Rect wa = SystemParameters.WorkArea;
            this.Width = Math.Min(680, Math.Max(480, wa.Width - 40));
            this.Height = Math.Min(640, Math.Max(440, wa.Height - 40));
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
                    <TextBlock Text='Global Settings &amp; Personalization' Foreground='#F4F4F5' FontSize='14' FontWeight='SemiBold' VerticalAlignment='Center'/>
                    <Border Background='#272730' BorderBrush='#383844' BorderThickness='1' CornerRadius='4' Padding='5,1' Margin='8,0,0,0' VerticalAlignment='Center'>
                        <TextBlock x:Name='VersionBadgeText' Text='v3.3.0' FontSize='10' FontWeight='Bold' Foreground='#D5A449'/>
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
                <Button x:Name='TabGeneralBtn' Style='{StaticResource DlgTabBtn}' Content='Schedule &amp; Display'/>
                <Button x:Name='TabUpdatesBtn' Style='{StaticResource DlgTabBtn}' Content='Updates &amp; Export'/>
                <Button x:Name='TabMutedBtn' Style='{StaticResource DlgTabBtn}' Content='Muted &amp; Verdicts'/>
            </StackPanel>
        </Border>

        <ScrollViewer Grid.Row='2' VerticalScrollBarVisibility='Auto' Padding='18,14'>
            <StackPanel>
                <!-- TAB 1: PULL-DOWN MULTI-SELECT LOGGING MODULES -->
                <StackPanel x:Name='PanelModules' Visibility='Visible'>
                    <TextBlock Text='PERSONALIZE WHAT GETS LOGGED (MULTI-SELECT PULL-DOWN)' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,6'/>
                    <TextBlock Text='Click the pull-down menu below to multi-select any combination of system features, or use Activate Everything to monitor the entire computer.'
                               Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>

                    <WrapPanel Margin='0,0,0,10'>
                        <Button x:Name='ActivateEverythingBtn' Style='{StaticResource DlgGoldBtn}' Content='Activate Everything' Margin='0,0,8,6'/>
                        <Button x:Name='PresetPrivacyBtn' Style='{StaticResource DlgDarkBtn}' Content='Privacy &amp; Network Only' Margin='0,0,8,6'/>
                        <Button x:Name='PresetMinimalBtn' Style='{StaticResource DlgDarkBtn}' Content='Minimal' Margin='0,0,8,6'/>
                        <Button x:Name='SelectNoneBtn' Style='{StaticResource DlgDarkBtn}' Content='Select None' Margin='0,0,0,6'/>
                    </WrapPanel>

                    <!-- Pull-down Multi-Select Header Button -->
                    <ToggleButton x:Name='ModulesDropdownBtn' IsChecked='True' Cursor='Hand' Margin='0,0,0,6'>
                        <ToggleButton.Template>
                            <ControlTemplate TargetType='ToggleButton'>
                                <Border Background='#23232B' BorderBrush='#D5A449' BorderThickness='1.2' CornerRadius='8' Padding='14,10'>
                                    <Grid>
                                        <ContentPresenter HorizontalAlignment='Left' VerticalAlignment='Center'/>
                                        <TextBlock Text='▾' Foreground='#D5A449' FontSize='14' FontWeight='Bold' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                                    </Grid>
                                </Border>
                            </ControlTemplate>
                        </ToggleButton.Template>
                        <TextBlock x:Name='ModulesSummaryText' Text='26 of 26 Logging Modules Selected' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                    </ToggleButton>

                    <!-- Expandable Multi-Select Checklist Panel (26 Windows Modules + Search Filter) -->
                    <Border x:Name='ModulesDropdownPanel' Background='#1F1F26' BorderBrush='#343440' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <Border Background='#151519' BorderBrush='#30303B' BorderThickness='1' CornerRadius='6' Height='30' Margin='0,0,0,10'>
                                <Grid>
                                    <TextBlock x:Name='ModulesFilterHint' Text='Filter 26 modules (e.g. battery, firewall, usb, clipboard)...' Foreground='#52525B' FontSize='11.5' VerticalAlignment='Center' Margin='9,0,0,0' IsHitTestVisible='False'/>
                                    <TextBox x:Name='ModulesFilterBox' Background='Transparent' Foreground='#F4F4F5' CaretBrush='#D5A449' BorderThickness='0' Padding='9,0' VerticalContentAlignment='Center' FontSize='12'/>
                                </Grid>
                            </Border>

                            <TextBlock Text='PROCESSES, APPS &amp; WINDOWS' Foreground='#D5A449' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogHidden' Content='Hidden Background Processes &amp; Silent Scripts (svchost, PowerShell, cmd, helpers)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogApps' Content='Visible Desktop Apps &amp; Active Window / Browser Tab Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogInstalledApps' Content='Software Installs &amp; Uninstalls (Windows Installed Apps Registry)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='NETWORK, WI-FI, FIREWALL &amp; DNS' Foreground='#34D399' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogNetwork' Content='Outbound External Network Connections (TCP sockets &amp; remote endpoints)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogListening' Content='Newly Opened Local Listening Ports' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogDns' Content='DNS Lookups &amp; Background Telemetry Domains' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogWifi' Content='Wi-Fi, Ethernet &amp; VPN Network Adapter Link Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogFirewall' Content='Windows Firewall Profile State Changes (Domain / Private / Public)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='HARDWARE, POWER, STORAGE, DISPLAY &amp; PERIPHERALS' Foreground='#60A5FA' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogBattery' Content='Battery Percentage, Charging &amp; Power Adapter State Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogPowerSleep' Content='System Sleep, Wake &amp; Kernel Power Transitions' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogUsb' Content='USB, Storage &amp; Plug-and-Play Hardware Connected / Disconnected' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogDrives' Content='Logical Drive / USB Volume Mounts &amp; Ejects' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogAudioBt' Content='Audio Output/Input &amp; Bluetooth Device Connections' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogDisplay' Content='Display / Monitor Attachments &amp; Resolution Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogPrinters' Content='Printer &amp; Print Spooler Document Jobs' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='SECURITY, PRIVACY, FILES, NOTIFICATIONS &amp; WINDOWS OS' Foreground='#F87171' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogDefender' Content='Windows Defender Real-Time Antivirus Protection Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogPrivacy' Content='Microphone, Webcam &amp; Location Hardware Access (Windows ConsentStore)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogClipboard' Content='Clipboard Copy Activity (Privacy-Safe Metadata: App &amp; Type Only)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogNotifications' Content='Windows Notification Popups &amp; Source App Detection' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogDownloads' Content='All Browser &amp; App Downloads (PDF, ZIP, Installers, Images, Docs)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogUserFiles' Content='Desktop &amp; Documents File Creations &amp; Modifications' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogFileDrops' Content='Executable &amp; Script File Drops in Temp / Downloads (.exe, .dll, .ps1, .msi)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogStartup' Content='Windows Startup / Registry Persistence Additions (HKCU Run / RunOnce)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogTasks' Content='Windows Scheduled Tasks (Silent background task triggers)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogServices' Content='Windows Service Start / Stop State Transitions' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,5'/>
                            <CheckBox x:Name='ChkLogWinUpdates' Content='Windows Event Log Alerts (App Crashes, System Errors &amp; Warnings)' Foreground='#E4E4E7' FontSize='12.2'/>
                        </StackPanel>
                    </Border>

                    <!-- Battery & Security Alert Quick Settings -->
                    <TextBlock Text='BATTERY INTERVAL &amp; SECURITY ALERTS' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12'>
                        <StackPanel>
                            <Grid Margin='0,0,0,10'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='190'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0' VerticalAlignment='Center'>
                                    <TextBlock Text='Battery Percentage Check Interval' Foreground='#F4F4F5' FontSize='12.5' FontWeight='SemiBold'/>
                                    <TextBlock Text='Also logs immediately whenever power adapter is plugged/unplugged.' Foreground='#A1A1AA' FontSize='11'/>
                                </StackPanel>
                                <ComboBox x:Name='BatteryIntervalCombo' Grid.Column='1' Height='30' VerticalAlignment='Center' FontSize='12'>
                                    <ComboBoxItem Content='Every 1 minute' Tag='1'/>
                                    <ComboBoxItem Content='Every 5 minutes (Default)' Tag='5'/>
                                    <ComboBoxItem Content='Every 15 minutes' Tag='15'/>
                                    <ComboBoxItem Content='Every 30 minutes' Tag='30'/>
                                </ComboBox>
                            </Grid>
                            <CheckBox x:Name='EnableSecurityNotifCheck' Content='Send Windows notification (&quot;Security: Suspicious Activity&quot;) when suspicious behavior is detected'
                                      Foreground='#FBBF24' FontSize='12.2'/>
                        </StackPanel>
                    </Border>
                </StackPanel>

                <!-- TAB 2: SCHEDULE, BEHAVIOR & DISPLAY -->
                <StackPanel x:Name='PanelGeneral' Visibility='Collapsed'>
                    <TextBlock Text='AUTO-PAUSE &amp; RESUME SCHEDULE (ALTERNATE LOGGING CYCLE)' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <CheckBox x:Name='AutoPauseResumeCheck' Content='Automatically stop (pause) logging after a set time, then resume and repeat'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,10'/>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='12'/>
                                    <ColumnDefinition Width='*'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0'>
                                    <TextBlock Text='Stop / Pause After Running For:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='AutoRunMinCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='5 minutes' Tag='5'/>
                                        <ComboBoxItem Content='10 minutes (Default)' Tag='10'/>
                                        <ComboBoxItem Content='15 minutes' Tag='15'/>
                                        <ComboBoxItem Content='30 minutes' Tag='30'/>
                                        <ComboBoxItem Content='60 minutes' Tag='60'/>
                                    </ComboBox>
                                </StackPanel>
                                <StackPanel Grid.Column='2'>
                                    <TextBlock Text='Resume Automatically After Pausing For:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='AutoPauseMinCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='1 minute' Tag='1'/>
                                        <ComboBoxItem Content='2 minutes (Default)' Tag='2'/>
                                        <ComboBoxItem Content='5 minutes' Tag='5'/>
                                        <ComboBoxItem Content='10 minutes' Tag='10'/>
                                        <ComboBoxItem Content='15 minutes' Tag='15'/>
                                    </ComboBox>
                                </StackPanel>
                            </Grid>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='BEHAVIOR, TRAY &amp; PRIVACY' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='In-Memory Privacy: Activity stays strictly in RAM and zero automatic log files are written to disk.'
                                       Foreground='#34D399' FontSize='11.5' TextWrapping='Wrap' Margin='0,0,0,10'/>
                            <CheckBox x:Name='StartWithWindowsCheck' Content='Launch Angel Core Logger automatically when Windows starts'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='StartMinCheck' Content='Start minimized to System Tray when Windows boots'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='CloseToTrayCheck' Content='Keep running in System Tray when clicking Close (✕)'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='AlwaysOnTopCheck' Content='Keep main window Always on Top of other windows'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
                            <CheckBox x:Name='MaskIpCheck' Content='Mask IP addresses (###.###.###.###) across views and exports'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,8'/>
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

                    <TextBlock Text='EXPORT SNAPSHOTS &amp; SETTINGS BACKUP' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='Save the current live activity stream, network connections, and hardware privacy report on demand, or back up / restore your settings:'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>
                            <WrapPanel>
                                <Button x:Name='ExportPdfBtn' Style='{StaticResource DlgGoldBtn}' Content='Save Styled PDF (.pdf)' Margin='0,0,8,8'/>
                                <Button x:Name='ExportCsvBtn' Style='{StaticResource DlgDarkBtn}' Content='Save Excel / CSV (.csv)' Margin='0,0,8,8'/>
                                <Button x:Name='ExportTxtBtn' Style='{StaticResource DlgDarkBtn}' Content='Save Plain Text (.txt)' Margin='0,0,8,8'/>
                                <Button x:Name='BackupSettingsBtn' Style='{StaticResource DlgDarkBtn}' Content='Backup Settings (.json)' Margin='0,0,8,8'/>
                                <Button x:Name='RestoreSettingsBtn' Style='{StaticResource DlgDarkBtn}' Content='Restore Settings (.json)' Margin='0,0,0,8'/>
                            </WrapPanel>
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

                <!-- TAB 4: MUTED PROCESSES & REMEMBERED SECURITY VERDICTS -->
                <StackPanel x:Name='PanelMuted' Visibility='Collapsed'>
                    <TextBlock Text='REMEMBERED APP SECURITY VERDICTS (SAFE / SUSPICIOUS / THREAT)' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='Verdicts set in the Event Inspector are remembered across relaunches. Clear an entry below to let Angel Core Logger re-evaluate it automatically:'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,8'/>
                            <ListBox x:Name='VerdictsListBox' Height='115' Background='#151518' Foreground='#E4E4E7' BorderBrush='#2E2E36' BorderThickness='1'
                                     FontFamily='Consolas' FontSize='12'/>
                            <Button x:Name='RemoveVerdictBtn' Style='{StaticResource DlgDarkBtn}' Content='Clear Selected Verdict' HorizontalAlignment='Left' Margin='0,8,0,0'/>
                        </StackPanel>
                    </Border>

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
                            <ListBox x:Name='ExcludedListBox' Height='130' Background='#151518' Foreground='#E4E4E7' BorderBrush='#2E2E36' BorderThickness='1'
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

            // Pull-down multi-select modules controls
            _modulesDropdownBtn = (ToggleButton)root.FindName("ModulesDropdownBtn");
            _modulesSummaryText = (TextBlock)root.FindName("ModulesSummaryText");
            _modulesDropdownPanel = (Border)root.FindName("ModulesDropdownPanel");
            _modulesDropdownBtn.Click += (s, e) =>
            {
                _modulesDropdownPanel.Visibility = (_modulesDropdownBtn.IsChecked == true) ? Visibility.Visible : Visibility.Collapsed;
            };

            _chkLogHidden = (CheckBox)root.FindName("ChkLogHidden");
            _chkLogApps = (CheckBox)root.FindName("ChkLogApps");
            _chkLogNetwork = (CheckBox)root.FindName("ChkLogNetwork");
            _chkLogListening = (CheckBox)root.FindName("ChkLogListening");
            _chkLogDns = (CheckBox)root.FindName("ChkLogDns");
            _chkLogPrivacy = (CheckBox)root.FindName("ChkLogPrivacy");
            _chkLogBattery = (CheckBox)root.FindName("ChkLogBattery");
            _chkLogNotifications = (CheckBox)root.FindName("ChkLogNotifications");
            _chkLogTasks = (CheckBox)root.FindName("ChkLogTasks");
            _chkLogServices = (CheckBox)root.FindName("ChkLogServices");
            _chkLogFileDrops = (CheckBox)root.FindName("ChkLogFileDrops");
            _chkLogStartup = (CheckBox)root.FindName("ChkLogStartup");
            _chkLogUsb = (CheckBox)root.FindName("ChkLogUsb");
            _chkLogAudioBt = (CheckBox)root.FindName("ChkLogAudioBt");
            _chkLogWifi = (CheckBox)root.FindName("ChkLogWifi");
            _chkLogClipboard = (CheckBox)root.FindName("ChkLogClipboard");
            _chkLogUserFiles = (CheckBox)root.FindName("ChkLogUserFiles");
            _chkLogInstalledApps = (CheckBox)root.FindName("ChkLogInstalledApps");
            _chkLogWinUpdates = (CheckBox)root.FindName("ChkLogWinUpdates");
            _chkLogDisplay = (CheckBox)root.FindName("ChkLogDisplay");
            _chkLogFirewall = (CheckBox)root.FindName("ChkLogFirewall");
            _chkLogDefender = (CheckBox)root.FindName("ChkLogDefender");
            _chkLogPowerSleep = (CheckBox)root.FindName("ChkLogPowerSleep");
            _chkLogDrives = (CheckBox)root.FindName("ChkLogDrives");
            _chkLogPrinters = (CheckBox)root.FindName("ChkLogPrinters");
            _chkLogDownloads = (CheckBox)root.FindName("ChkLogDownloads");

            _allModuleChecks = new[]
            {
                _chkLogHidden, _chkLogApps, _chkLogInstalledApps,
                _chkLogNetwork, _chkLogListening, _chkLogDns, _chkLogWifi, _chkLogFirewall,
                _chkLogBattery, _chkLogPowerSleep, _chkLogUsb, _chkLogDrives, _chkLogAudioBt, _chkLogDisplay, _chkLogPrinters,
                _chkLogDefender, _chkLogPrivacy, _chkLogClipboard, _chkLogNotifications, _chkLogDownloads, _chkLogUserFiles,
                _chkLogFileDrops, _chkLogStartup, _chkLogTasks, _chkLogServices, _chkLogWinUpdates
            };
            foreach (CheckBox cb in _allModuleChecks)
            {
                cb.Click += (s, e) => UpdateModulesSummaryText();
            }

            _modulesFilterBox = (TextBox)root.FindName("ModulesFilterBox");
            TextBlock filterHint = (TextBlock)root.FindName("ModulesFilterHint");
            _modulesFilterBox.TextChanged += (s, e) =>
            {
                string q = (_modulesFilterBox.Text ?? "").Trim().ToLowerInvariant();
                filterHint.Visibility = string.IsNullOrEmpty(q) ? Visibility.Visible : Visibility.Collapsed;
                foreach (CheckBox cb in _allModuleChecks)
                {
                    string txt = Convert.ToString(cb.Content ?? "").ToLowerInvariant();
                    cb.Visibility = (string.IsNullOrEmpty(q) || txt.Contains(q)) ? Visibility.Visible : Visibility.Collapsed;
                }
            };

            ((Button)root.FindName("ActivateEverythingBtn")).Click += (s, e) => SetAllModules(true);
            ((Button)root.FindName("SelectNoneBtn")).Click += (s, e) => SetAllModules(false);
            ((Button)root.FindName("PresetPrivacyBtn")).Click += (s, e) =>
            {
                SetAllModules(false);
                _chkLogNetwork.IsChecked = true;
                _chkLogListening.IsChecked = true;
                _chkLogDns.IsChecked = true;
                _chkLogWifi.IsChecked = true;
                _chkLogFirewall.IsChecked = true;
                _chkLogDefender.IsChecked = true;
                _chkLogPrivacy.IsChecked = true;
                _chkLogClipboard.IsChecked = true;
                _chkLogNotifications.IsChecked = true;
                _chkLogFileDrops.IsChecked = true;
                _chkLogStartup.IsChecked = true;
                UpdateModulesSummaryText();
            };
            ((Button)root.FindName("PresetMinimalBtn")).Click += (s, e) =>
            {
                SetAllModules(false);
                _chkLogApps.IsChecked = true;
                _chkLogPrivacy.IsChecked = true;
                _chkLogBattery.IsChecked = true;
                _chkLogDefender.IsChecked = true;
                _chkLogFirewall.IsChecked = true;
                _chkLogFileDrops.IsChecked = true;
                _chkLogStartup.IsChecked = true;
                UpdateModulesSummaryText();
            };

            _batteryIntervalCombo = (ComboBox)root.FindName("BatteryIntervalCombo");
            _enableSecurityNotifCheck = (CheckBox)root.FindName("EnableSecurityNotifCheck");

            // Schedule & General controls
            _autoPauseResumeCheck = (CheckBox)root.FindName("AutoPauseResumeCheck");
            _autoRunMinCombo = (ComboBox)root.FindName("AutoRunMinCombo");
            _autoPauseMinCombo = (ComboBox)root.FindName("AutoPauseMinCombo");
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
            ((Button)root.FindName("ExportCsvBtn")).Click += (s, e) =>
            {
                if (_onExportCsvReport != null) _onExportCsvReport();
            };
            ((Button)root.FindName("ExportTxtBtn")).Click += (s, e) =>
            {
                if (_onExportTextReport != null) _onExportTextReport();
            };
            ((Button)root.FindName("BackupSettingsBtn")).Click += (s, e) => BackupSettingsToFile();
            ((Button)root.FindName("RestoreSettingsBtn")).Click += (s, e) => RestoreSettingsFromFile();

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
                    "Reset all logging modules, schedules, remembered verdicts, and muted processes to defaults?",
                    "Reset Settings", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res == MessageBoxResult.Yes)
                {
                    _settings.ApplyDefaults();
                    PopulateFields();
                }
            };

            // Remembered verdicts & muted processes
            _verdictsListBox = (ListBox)root.FindName("VerdictsListBox");
            ((Button)root.FindName("RemoveVerdictBtn")).Click += (s, e) =>
            {
                if (_verdictsListBox.SelectedItem != null)
                {
                    string sel = _verdictsListBox.SelectedItem.ToString();
                    int sep = sel.IndexOf(" -> ");
                    if (sep > 0)
                    {
                        string procKey = sel.Substring(0, sep).Trim();
                        _settings.ProcessVerdicts.Remove(procKey);
                    }
                    _verdictsListBox.Items.Remove(sel);
                }
            };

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

        private void SetAllModules(bool enabled)
        {
            foreach (CheckBox cb in _allModuleChecks)
            {
                cb.IsChecked = enabled;
            }
            UpdateModulesSummaryText();
        }

        private void UpdateModulesSummaryText()
        {
            int count = 0;
            foreach (CheckBox cb in _allModuleChecks)
            {
                if (cb.IsChecked == true) count++;
            }
            _modulesSummaryText.Text = string.Format("{0} of {1} Logging Modules Selected", count, _allModuleChecks.Length);
        }

        private void PopulateFields()
        {
            _chkLogHidden.IsChecked = _settings.LogHiddenProcesses;
            _chkLogApps.IsChecked = _settings.LogAppsAndWindows;
            _chkLogNetwork.IsChecked = _settings.LogNetworkConnections;
            _chkLogListening.IsChecked = _settings.LogListeningPorts;
            _chkLogDns.IsChecked = _settings.LogDnsLookups;
            _chkLogPrivacy.IsChecked = _settings.LogHardwarePrivacy;
            _chkLogBattery.IsChecked = _settings.LogBatteryStatus;
            _chkLogNotifications.IsChecked = _settings.LogNotifications;
            _chkLogTasks.IsChecked = _settings.LogScheduledTasks;
            _chkLogServices.IsChecked = _settings.LogWindowsServices;
            _chkLogFileDrops.IsChecked = _settings.LogFileDrops;
            _chkLogStartup.IsChecked = _settings.LogStartupChanges;
            _chkLogUsb.IsChecked = _settings.LogUsbDevices;
            _chkLogAudioBt.IsChecked = _settings.LogAudioBluetooth;
            _chkLogWifi.IsChecked = _settings.LogWifiNetwork;
            _chkLogClipboard.IsChecked = _settings.LogClipboardActivity;
            _chkLogUserFiles.IsChecked = _settings.LogUserFileActivity;
            _chkLogInstalledApps.IsChecked = _settings.LogInstalledApps;
            _chkLogWinUpdates.IsChecked = _settings.LogWindowsUpdates;
            _chkLogDisplay.IsChecked = _settings.LogDisplaySession;
            _chkLogFirewall.IsChecked = _settings.LogFirewallChanges;
            _chkLogDefender.IsChecked = _settings.LogDefenderStatus;
            _chkLogPowerSleep.IsChecked = _settings.LogPowerSleepWake;
            _chkLogDrives.IsChecked = _settings.LogDriveStorage;
            _chkLogPrinters.IsChecked = _settings.LogPrinterActivity;
            _chkLogDownloads.IsChecked = _settings.LogBrowserDownloads;
            UpdateModulesSummaryText();

            SelectComboByTag(_batteryIntervalCombo, _settings.BatteryIntervalMinutes.ToString(), 1);
            _enableSecurityNotifCheck.IsChecked = _settings.EnableSecurityNotifications;

            _autoPauseResumeCheck.IsChecked = _settings.AutoPauseResumeEnabled;
            SelectComboByTag(_autoRunMinCombo, _settings.AutoRunMinutes.ToString(), 1);
            SelectComboByTag(_autoPauseMinCombo, _settings.AutoPauseMinutes.ToString(), 1);

            _startWithWindowsCheck.IsChecked = _settings.StartWithWindows;
            _startMinCheck.IsChecked = _settings.StartMinimizedToTray;
            _closeToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
            _alwaysOnTopCheck.IsChecked = _settings.AlwaysOnTop;
            _maskIpCheck.IsChecked = _settings.MaskIp;
            _deepHiddenCheck.IsChecked = _settings.DeepHiddenMode;
            _autoCheckUpdatesCheck.IsChecked = _settings.AutoCheckUpdates;

            SelectComboByTag(_pollSpeedCombo, _settings.PollIntervalMs.ToString(), 1);
            SelectComboByTag(_maxEventsCombo, _settings.MaxEventsInMemory.ToString(), 1);

            _verdictsListBox.Items.Clear();
            if (_settings.ProcessVerdicts != null)
            {
                foreach (KeyValuePair<string, string> kv in _settings.ProcessVerdicts)
                {
                    _verdictsListBox.Items.Add(string.Format("{0} -> {1}", kv.Key, kv.Value));
                }
            }

            _excludedListBox.Items.Clear();
            foreach (string proc in _settings.ExcludedProcesses)
            {
                _excludedListBox.Items.Add(proc);
            }
        }

        private void BackupSettingsToFile()
        {
            try
            {
                Microsoft.Win32.SaveFileDialog sfd = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Backup Angel Core Logger Settings",
                    Filter = "JSON Settings Backup (*.json)|*.json|All Files (*.*)|*.*",
                    DefaultExt = ".json",
                    FileName = string.Format("AngelCoreSettings_{0:yyyy-MM-dd}.json", DateTime.Now)
                };
                if (sfd.ShowDialog(this) != true) return;
                ApplyUiToSettings();
                _settings.SaveToFile(sfd.FileName);
                MessageBox.Show(this, "Settings backup saved successfully:\n" + sfd.FileName, "Backup Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save settings backup:\n" + ex.Message, "Backup Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RestoreSettingsFromFile()
        {
            try
            {
                Microsoft.Win32.OpenFileDialog ofd = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Restore Angel Core Logger Settings",
                    Filter = "JSON Settings Backup (*.json)|*.json|All Files (*.*)|*.*"
                };
                if (ofd.ShowDialog(this) != true) return;
                AppSettings imported = AppSettings.LoadFromFile(ofd.FileName, false);
                CopySettings(imported, _settings);
                _settings.Save();
                PopulateFields();
                MessageBox.Show(this, "Settings restored! Click Save Settings to apply immediately.", "Restore Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not restore settings:\n" + ex.Message, "Restore Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void CopySettings(AppSettings src, AppSettings dst)
        {
            dst.MaskIp = src.MaskIp;
            dst.DeepHiddenMode = src.DeepHiddenMode;
            dst.StartWithWindows = src.StartWithWindows;
            dst.StartMinimizedToTray = src.StartMinimizedToTray;
            dst.MinimizeToTrayOnClose = src.MinimizeToTrayOnClose;
            dst.AlwaysOnTop = src.AlwaysOnTop;
            dst.AutoCheckUpdates = src.AutoCheckUpdates;
            dst.PollIntervalMs = src.PollIntervalMs;
            dst.MaxEventsInMemory = src.MaxEventsInMemory;
            dst.LogHiddenProcesses = src.LogHiddenProcesses;
            dst.LogAppsAndWindows = src.LogAppsAndWindows;
            dst.LogNetworkConnections = src.LogNetworkConnections;
            dst.LogListeningPorts = src.LogListeningPorts;
            dst.LogDnsLookups = src.LogDnsLookups;
            dst.LogHardwarePrivacy = src.LogHardwarePrivacy;
            dst.LogScheduledTasks = src.LogScheduledTasks;
            dst.LogWindowsServices = src.LogWindowsServices;
            dst.LogFileDrops = src.LogFileDrops;
            dst.LogStartupChanges = src.LogStartupChanges;
            dst.LogBatteryStatus = src.LogBatteryStatus;
            dst.LogNotifications = src.LogNotifications;
            dst.LogUsbDevices = src.LogUsbDevices;
            dst.LogAudioBluetooth = src.LogAudioBluetooth;
            dst.LogWifiNetwork = src.LogWifiNetwork;
            dst.LogClipboardActivity = src.LogClipboardActivity;
            dst.LogUserFileActivity = src.LogUserFileActivity;
            dst.LogInstalledApps = src.LogInstalledApps;
            dst.LogWindowsUpdates = src.LogWindowsUpdates;
            dst.LogDisplaySession = src.LogDisplaySession;
            dst.LogFirewallChanges = src.LogFirewallChanges;
            dst.LogDefenderStatus = src.LogDefenderStatus;
            dst.LogPowerSleepWake = src.LogPowerSleepWake;
            dst.LogDriveStorage = src.LogDriveStorage;
            dst.LogPrinterActivity = src.LogPrinterActivity;
            dst.LogBrowserDownloads = src.LogBrowserDownloads;
            dst.BatteryIntervalMinutes = src.BatteryIntervalMinutes;
            dst.AutoPauseResumeEnabled = src.AutoPauseResumeEnabled;
            dst.AutoRunMinutes = src.AutoRunMinutes;
            dst.AutoPauseMinutes = src.AutoPauseMinutes;
            dst.EnableSecurityNotifications = src.EnableSecurityNotifications;
            dst.ProcessVerdicts = new Dictionary<string, string>(src.ProcessVerdicts ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            dst.ExcludedProcesses = new List<string>(src.ExcludedProcesses ?? new List<string>());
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

        private void ApplyUiToSettings()
        {
            _settings.LogHiddenProcesses = _chkLogHidden.IsChecked == true;
            _settings.LogAppsAndWindows = _chkLogApps.IsChecked == true;
            _settings.LogNetworkConnections = _chkLogNetwork.IsChecked == true;
            _settings.LogListeningPorts = _chkLogListening.IsChecked == true;
            _settings.LogDnsLookups = _chkLogDns.IsChecked == true;
            _settings.LogHardwarePrivacy = _chkLogPrivacy.IsChecked == true;
            _settings.LogBatteryStatus = _chkLogBattery.IsChecked == true;
            _settings.LogNotifications = _chkLogNotifications.IsChecked == true;
            _settings.LogScheduledTasks = _chkLogTasks.IsChecked == true;
            _settings.LogWindowsServices = _chkLogServices.IsChecked == true;
            _settings.LogFileDrops = _chkLogFileDrops.IsChecked == true;
            _settings.LogStartupChanges = _chkLogStartup.IsChecked == true;
            _settings.LogUsbDevices = _chkLogUsb.IsChecked == true;
            _settings.LogAudioBluetooth = _chkLogAudioBt.IsChecked == true;
            _settings.LogWifiNetwork = _chkLogWifi.IsChecked == true;
            _settings.LogClipboardActivity = _chkLogClipboard.IsChecked == true;
            _settings.LogUserFileActivity = _chkLogUserFiles.IsChecked == true;
            _settings.LogInstalledApps = _chkLogInstalledApps.IsChecked == true;
            _settings.LogWindowsUpdates = _chkLogWinUpdates.IsChecked == true;
            _settings.LogDisplaySession = _chkLogDisplay.IsChecked == true;
            _settings.LogFirewallChanges = _chkLogFirewall.IsChecked == true;
            _settings.LogDefenderStatus = _chkLogDefender.IsChecked == true;
            _settings.LogPowerSleepWake = _chkLogPowerSleep.IsChecked == true;
            _settings.LogDriveStorage = _chkLogDrives.IsChecked == true;
            _settings.LogPrinterActivity = _chkLogPrinters.IsChecked == true;
            _settings.LogBrowserDownloads = _chkLogDownloads.IsChecked == true;

            _settings.BatteryIntervalMinutes = ReadComboTagInt(_batteryIntervalCombo, 5);
            _settings.EnableSecurityNotifications = _enableSecurityNotifCheck.IsChecked == true;
            _settings.AutoPauseResumeEnabled = _autoPauseResumeCheck.IsChecked == true;
            _settings.AutoRunMinutes = ReadComboTagInt(_autoRunMinCombo, 10);
            _settings.AutoPauseMinutes = ReadComboTagInt(_autoPauseMinCombo, 2);

            _settings.StartWithWindows = _startWithWindowsCheck.IsChecked == true;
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
        }

        private void SaveAndClose()
        {
            ApplyUiToSettings();
            _settings.Save();

            StartupManager.SetStartupRegistry(_exePath, _settings.StartWithWindows, _settings.StartMinimizedToTray);

            if (_onSettingsChanged != null) _onSettingsChanged();
            this.Close();
        }
    }
}
