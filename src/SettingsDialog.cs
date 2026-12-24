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
        private CheckBox _chkLogCpuSpikes, _chkLogMemorySpikes, _chkLogUdpSockets, _chkLogHostsFile, _chkLogProxyVpn;
        private CheckBox _chkLogEnvVar, _chkLogLocalUsers, _chkLogRdp, _chkLogSharedFolders, _chkLogRecycleBin;
        private CheckBox _chkLogRecentDocs, _chkLogPowerPlan, _chkLogSystemTime, _chkLogKernelDrivers;
        private CheckBox _chkLogCpuEveryPart, _chkLogGpuActivity, _chkLogDiskIoActivity, _chkLogNetBandwidth, _chkLogSystemToggles, _chkLogThermalSensors;
        private CheckBox _chkLogBrowserExt, _chkLogWinCerts, _chkLogDefenderExcl, _chkLogUac, _chkLogMappedDrives, _chkLogArpLan, _chkLogWinFeatures;
        private CheckBox _chkLogComPorts, _chkLogFonts, _chkLogAccessibility, _chkLogVms, _chkLogCrashDumps, _chkLogStoreApps, _chkLogTcpStates;
        private CheckBox[] _allModuleChecks;

        // Alternate battery, schedules, quiet hours & security notifications
        private ComboBox _batteryIntervalCombo;
        private CheckBox _autoPauseResumeCheck;
        private ComboBox _autoRunMinCombo;
        private ComboBox _autoPauseMinCombo;
        private CheckBox _autoPauseLowBatteryCheck;
        private ComboBox _autoClearCombo;
        private CheckBox _quietHoursCheck;
        private ComboBox _quietStartCombo;
        private ComboBox _quietEndCombo;
        private CheckBox _enableSecurityNotifCheck;
        private CheckBox _autoDismissSecurityNotifCheck;

        // Display, theme, layout & general controls
        private ComboBox _accentThemeCombo;
        private ComboBox _opacityCombo;
        private CheckBox _compactCardsCheck;
        private CheckBox _use12HourTimeCheck;
        private CheckBox _showSchematicCheck;
        private CheckBox _showVitalsStripCheck;
        private CheckBox _showVerdictPillsCheck;
        private CheckBox _startPausedCheck;
        private CheckBox _rememberBoundsCheck;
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
        private ListBox _ignoreListBox;
        private TextBox _addIgnoreBox;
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
        <Style TargetType='CheckBox'>
            <Setter Property='HorizontalAlignment' Value='Stretch'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='6,4'/>
            <Setter Property='Template'>
                <Setter.Value>
                    <ControlTemplate TargetType='CheckBox'>
                        <Border x:Name='RowBd' Background='Transparent' CornerRadius='6' Padding='{TemplateBinding Padding}'>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='66'/>
                                </Grid.ColumnDefinitions>
                                <ContentPresenter Grid.Column='0' VerticalAlignment='Center' HorizontalAlignment='Left' Margin='0,0,10,0' RecognizesAccessKey='True'/>
                                <Border x:Name='SwitchTrack' Grid.Column='1' Width='56' Height='22' CornerRadius='11' Background='#2A2A34' BorderBrush='#3E3E4C' BorderThickness='1' HorizontalAlignment='Right' VerticalAlignment='Center'>
                                    <Grid>
                                        <TextBlock x:Name='SwitchStateTxt' Text='OFF' FontSize='9' FontWeight='Bold' FontFamily='Consolas' Foreground='#8A8A98' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,7,0'/>
                                        <Ellipse x:Name='SwitchThumb' Width='16' Height='16' Fill='#8A8A98' HorizontalAlignment='Left' VerticalAlignment='Center' Margin='2,0,0,0'/>
                                    </Grid>
                                </Border>
                            </Grid>
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property='IsMouseOver' Value='True'>
                                <Setter TargetName='RowBd' Property='Background' Value='#25252E'/>
                            </Trigger>
                            <Trigger Property='IsChecked' Value='True'>
                                <Setter TargetName='SwitchTrack' Property='Background' Value='#1F9D55'/>
                                <Setter TargetName='SwitchTrack' Property='BorderBrush' Value='#34D399'/>
                                <Setter TargetName='SwitchThumb' Property='HorizontalAlignment' Value='Right'/>
                                <Setter TargetName='SwitchThumb' Property='Margin' Value='0,0,2,0'/>
                                <Setter TargetName='SwitchThumb' Property='Fill' Value='#FFFFFF'/>
                                <Setter TargetName='SwitchStateTxt' Property='Text' Value='ON'/>
                                <Setter TargetName='SwitchStateTxt' Property='HorizontalAlignment' Value='Left'/>
                                <Setter TargetName='SwitchStateTxt' Property='Margin' Value='8,0,0,0'/>
                                <Setter TargetName='SwitchStateTxt' Property='Foreground' Value='#FFFFFF'/>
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
                        <TextBlock x:Name='VersionBadgeText' Text='v3.9.0' FontSize='10' FontWeight='Bold' Foreground='#D5A449'/>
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
                    <TextBlock Text='PERSONALIZE WHAT GETS LOGGED (ON / OFF TOGGLE SWITCHES)' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,6'/>
                    <TextBlock Text='Flip any of the 60 live Windows hardware, CPU, network, browser, kernel, and system toggle switches ON or OFF below, or click Activate Everything to log every part of the computer.'
                               Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,10'/>

                    <WrapPanel Margin='0,0,0,10'>
                        <Button x:Name='ActivateEverythingBtn' Style='{StaticResource DlgGoldBtn}' Content='Activate Everything' Margin='0,0,8,6'/>
                        <Button x:Name='PresetPrivacyBtn' Style='{StaticResource DlgDarkBtn}' Content='Privacy &amp; Network Only' Margin='0,0,8,6'/>
                        <Button x:Name='PresetMinimalBtn' Style='{StaticResource DlgDarkBtn}' Content='Minimal' Margin='0,0,8,6'/>
                        <Button x:Name='SelectNoneBtn' Style='{StaticResource DlgDarkBtn}' Content='Turn All Off' Margin='0,0,0,6'/>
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
                        <TextBlock x:Name='ModulesSummaryText' Text='60 of 60 Logging Switches ON' Foreground='#F4F4F5' FontSize='13' FontWeight='SemiBold'/>
                    </ToggleButton>

                    <!-- Expandable Multi-Select Checklist Panel (60 Windows Modules + Search Filter) -->
                    <Border x:Name='ModulesDropdownPanel' Background='#1F1F26' BorderBrush='#343440' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <Border Background='#151519' BorderBrush='#30303B' BorderThickness='1' CornerRadius='6' Height='30' Margin='0,0,0,10'>
                                <Grid>
                                    <TextBlock x:Name='ModulesFilterHint' Text='Filter 60 switches (e.g. cpu, gpu, cert, uac, lan, browser, vm, crash)...' Foreground='#52525B' FontSize='11.5' VerticalAlignment='Center' Margin='9,0,0,0' IsHitTestVisible='False'/>
                                    <TextBox x:Name='ModulesFilterBox' Background='Transparent' Foreground='#F4F4F5' CaretBrush='#D5A449' BorderThickness='0' Padding='9,0' VerticalContentAlignment='Center' FontSize='12'/>
                                </Grid>
                            </Border>

                            <TextBlock Text='CPU, GPU, DISK, THERMAL &amp; PROCESSES (EVERY PART OF THE PC)' Foreground='#D5A449' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogCpuEveryPart' Content='CPU Continuous Full Telemetry (Load %, Clock MHz, Cores &amp; Top CPU Processes)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogCpuSpikes' Content='CPU High-Load Spike Alerts (&gt;85% CPU + Top Culprit Process)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogMemorySpikes' Content='Memory / RAM Pressure Spikes &amp; Top Consumer Detection (&gt;85% RAM)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogGpuActivity' Content='GPU / Graphics Adapter Load, VRAM &amp; Display Engine Telemetry' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDiskIoActivity' Content='Disk Drive Read/Write I/O Throughput &amp; Active Storage Queue' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogThermalSensors' Content='Hardware Thermal &amp; CPU/Motherboard Temperature Zone Sensors' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogHidden' Content='Hidden Background Processes &amp; Silent Scripts (svchost, PowerShell, cmd, helpers)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogApps' Content='Visible Desktop Apps &amp; Active Window / Browser Tab Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogInstalledApps' Content='Software Installs &amp; Uninstalls (Windows Installed Apps Registry)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogStoreApps' Content='Microsoft Store / UWP App Installs &amp; Background Updates' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogVms' Content='Virtualization &amp; Container Engines (WSL2, Hyper-V, Docker, VMware, VirtualBox)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogCrashDumps' Content='Application Crash Dumps &amp; Kernel Minidumps (.dmp files)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='NETWORK, BANDWIDTH, LAN, WI-FI, PROXY, HOSTS, FIREWALL &amp; DNS' Foreground='#34D399' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogNetBandwidth' Content='Network Adapter Live Bandwidth (Download / Upload KB/s Throughput)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogNetwork' Content='Outbound External Network Connections (TCP sockets &amp; remote endpoints)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogUdpSockets' Content='UDP Network Endpoints &amp; Streaming / Discovery Sockets' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogTcpStates' Content='Suspicious TCP Socket Bursts (High Outbound SYN_SENT / Port Scans)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogListening' Content='Newly Opened Local Listening Ports' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDns' Content='DNS Lookups &amp; Background Telemetry Domains' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogWifi' Content='Wi-Fi, Ethernet &amp; VPN Network Adapter Link Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogArpLan' Content='Local LAN / ARP Neighbor Devices Discovered on Your Network' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogProxyVpn' Content='Windows System Proxy &amp; Auto-Config URL Changes (WinINET)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogHostsFile' Content='Windows Hosts File Modifications (drivers\etc\hosts hijack guard)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogFirewall' Content='Windows Firewall Profile State Changes (Domain / Private / Public)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogSharedFolders' Content='SMB Network Shared Folders Added or Removed (Win32_Share)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogMappedDrives' Content='Mapped Network Drives Connected or Disconnected' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='HARDWARE, POWER, STORAGE, DISPLAY, COM PORTS &amp; PERIPHERALS' Foreground='#60A5FA' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogBattery' Content='Battery Percentage, Charging &amp; Power Adapter State Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogPowerSleep' Content='System Sleep, Wake &amp; Kernel Power Transitions' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogPowerPlan' Content='Windows Power Plan Switches (Balanced / High Performance / Saver)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogUsb' Content='USB, Storage &amp; Plug-and-Play Hardware Connected / Disconnected' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDrives' Content='Logical Drive / USB Volume Mounts &amp; Ejects' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogComPorts' Content='Serial / COM Hardware Port Attachments &amp; Removals' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogAudioBt' Content='Audio Output/Input &amp; Bluetooth Device Connections' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDisplay' Content='Display / Monitor Attachments &amp; Resolution Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogPrinters' Content='Printer &amp; Print Spooler Document Jobs' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='FILES, BROWSER EXTENSIONS, CLIPBOARD &amp; USER ACTIVITY' Foreground='#C084FC' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogBrowserExt' Content='Browser Extensions Installed or Removed (Chrome / Edge / Brave)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogClipboard' Content='Clipboard Copy Activity (Privacy-Safe Metadata: App &amp; Type Only)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogNotifications' Content='Windows Notification Popups &amp; Source App Detection' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDownloads' Content='All Browser &amp; App Downloads (PDF, ZIP, Installers, Images, Docs)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogUserFiles' Content='Desktop &amp; Documents File Creations &amp; Modifications' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogFileDrops' Content='Executable &amp; Script File Drops in Temp / Downloads (.exe, .dll, .ps1, .msi)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogRecycleBin' Content='Recycle Bin File Deletions &amp; Empties' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogRecentDocs' Content='Windows Recent Documents &amp; Quick Access File Opens' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogFonts' Content='System &amp; User Font Installations' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,9'/>

                            <TextBlock Text='WINDOWS SWITCHES, SECURITY, CERTS, UAC, ACCOUNTS &amp; KERNEL OS' Foreground='#F87171' FontSize='9.5' FontWeight='Bold' Margin='0,0,0,6'/>
                            <CheckBox x:Name='ChkLogSystemToggles' Content='Windows System ON/OFF Switches (Dark Mode, Airplane Mode, Game Mode, Transparency, Clipboard)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogAccessibility' Content='Windows Accessibility Tools Toggled ON/OFF (Magnifier, Narrator, OSK, Sticky Keys)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDefender' Content='Windows Defender Real-Time Antivirus Protection Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogDefenderExcl' Content='Windows Defender Exclusion Path / Process Tampering' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogWinCerts' Content='Windows Trusted Root Certificate Store Additions (CA Hijack Guard)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogUac' Content='UAC Privilege Elevation Prompts &amp; Admin Tool Launches (regedit, mmc, taskmgr)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogPrivacy' Content='Microphone, Webcam &amp; Location Hardware Access (Windows ConsentStore)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogStartup' Content='Windows Startup / Registry Persistence Additions (HKCU Run / RunOnce)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogTasks' Content='Windows Scheduled Tasks (Silent background task triggers)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogServices' Content='Windows Service Start / Stop State Transitions' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogKernelDrivers' Content='Windows Kernel Drivers Loaded / Stopped (Win32_SystemDriver)' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogWinFeatures' Content='Windows Optional Features &amp; OS Components Enabled' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogLocalUsers' Content='Local Windows User Account Additions &amp; Removals' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogRdp' Content='Remote Desktop (RDP) &amp; Interactive Console Session Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogEnvVar' Content='User &amp; System Environment Variable / PATH Modifications' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
                            <CheckBox x:Name='ChkLogSystemTime' Content='System Timezone &amp; Clock Configuration Changes' Foreground='#E4E4E7' FontSize='12.2' Margin='0,0,0,3'/>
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
                                      Foreground='#FBBF24' FontSize='12.2' Margin='0,0,0,4'/>
                            <CheckBox x:Name='AutoDismissSecurityNotifCheck' Content='Auto-dismiss security notifications after a few seconds (OFF = stay pinned in Notification Center)'
                                      Foreground='#A1A1AA' FontSize='12.2'/>
                        </StackPanel>
                    </Border>
                </StackPanel>

                <!-- TAB 2: SCHEDULE, AUTOMATION, THEME & DISPLAY -->
                <StackPanel x:Name='PanelGeneral' Visibility='Collapsed'>
                    <TextBlock Text='AUTOMATION, TIMEOUT CYCLE &amp; QUIET HOURS' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <CheckBox x:Name='AutoPauseResumeCheck' Content='Automatically stop (pause) logging after a set time, then resume and repeat'
                                      Foreground='#E4E4E7' FontSize='12.5' Margin='0,0,0,10'/>
                            <Grid Margin='0,0,0,12'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='12'/>
                                    <ColumnDefinition Width='*'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0'>
                                    <TextBlock Text='Stop / Pause After Running For:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='AutoRunMinCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='1 minute' Tag='1'/>
                                        <ComboBoxItem Content='2 minutes' Tag='2'/>
                                        <ComboBoxItem Content='5 minutes' Tag='5'/>
                                        <ComboBoxItem Content='10 minutes (Default)' Tag='10'/>
                                        <ComboBoxItem Content='15 minutes' Tag='15'/>
                                        <ComboBoxItem Content='30 minutes' Tag='30'/>
                                        <ComboBoxItem Content='60 minutes (1 hr)' Tag='60'/>
                                        <ComboBoxItem Content='120 minutes (2 hrs)' Tag='120'/>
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
                                        <ComboBoxItem Content='30 minutes' Tag='30'/>
                                        <ComboBoxItem Content='60 minutes (1 hr)' Tag='60'/>
                                    </ComboBox>
                                </StackPanel>
                            </Grid>

                            <CheckBox x:Name='AutoPauseLowBatteryCheck' Content='Auto-pause logging if laptop battery drops below 15% while unplugged'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,10'/>

                            <Grid Margin='0,0,0,12'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='210'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0' VerticalAlignment='Center'>
                                    <TextBlock Text='Auto-Clear Live Feed Schedule' Foreground='#F4F4F5' FontSize='12.3' FontWeight='SemiBold'/>
                                    <TextBlock Text='Automatically clears old in-memory feed cards on a recurring timer.' Foreground='#A1A1AA' FontSize='11'/>
                                </StackPanel>
                                <ComboBox x:Name='AutoClearCombo' Grid.Column='1' Height='30' VerticalAlignment='Center' FontSize='12'>
                                    <ComboBoxItem Content='Never (Keep until buffer limit)' Tag='0'/>
                                    <ComboBoxItem Content='Every 30 minutes' Tag='30'/>
                                    <ComboBoxItem Content='Every 1 hour' Tag='60'/>
                                    <ComboBoxItem Content='Every 4 hours' Tag='240'/>
                                    <ComboBoxItem Content='Every 24 hours' Tag='1440'/>
                                </ComboBox>
                            </Grid>

                            <CheckBox x:Name='QuietHoursCheck' Content='Enable Quiet Hours (suppress Windows security popup notifications during quiet window)'
                                      Foreground='#FBBF24' FontSize='12.3' Margin='0,0,0,8'/>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='12'/>
                                    <ColumnDefinition Width='*'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0'>
                                    <TextBlock Text='Quiet Hours Start:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='QuietStartCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='20:00 (8:00 PM)' Tag='20'/>
                                        <ComboBoxItem Content='21:00 (9:00 PM)' Tag='21'/>
                                        <ComboBoxItem Content='22:00 (10:00 PM - Default)' Tag='22'/>
                                        <ComboBoxItem Content='23:00 (11:00 PM)' Tag='23'/>
                                        <ComboBoxItem Content='00:00 (12:00 AM)' Tag='0'/>
                                    </ComboBox>
                                </StackPanel>
                                <StackPanel Grid.Column='2'>
                                    <TextBlock Text='Quiet Hours End:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='QuietEndCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='05:00 (5:00 AM)' Tag='5'/>
                                        <ComboBoxItem Content='06:00 (6:00 AM)' Tag='6'/>
                                        <ComboBoxItem Content='07:00 (7:00 AM - Default)' Tag='7'/>
                                        <ComboBoxItem Content='08:00 (8:00 AM)' Tag='8'/>
                                        <ComboBoxItem Content='09:00 (9:00 AM)' Tag='9'/>
                                    </ComboBox>
                                </StackPanel>
                            </Grid>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='DISPLAY, ACCENT THEME &amp; LAYOUT CUSTOMIZATION' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <Grid Margin='0,0,0,12'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='12'/>
                                    <ColumnDefinition Width='*'/>
                                </Grid.ColumnDefinitions>
                                <StackPanel Grid.Column='0'>
                                    <TextBlock Text='Accent Color Theme:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='AccentThemeCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='Gold Classic (#D5A449)' Tag='#D5A449'/>
                                        <ComboBoxItem Content='Emerald Cyber (#34D399)' Tag='#34D399'/>
                                        <ComboBoxItem Content='Electric Blue (#60A5FA)' Tag='#60A5FA'/>
                                        <ComboBoxItem Content='Violet Pulse (#C084FC)' Tag='#C084FC'/>
                                        <ComboBoxItem Content='Crimson Alert (#F87171)' Tag='#F87171'/>
                                    </ComboBox>
                                </StackPanel>
                                <StackPanel Grid.Column='2'>
                                    <TextBlock Text='Main Window Opacity:' Foreground='#A1A1AA' FontSize='11.5' Margin='0,0,0,4'/>
                                    <ComboBox x:Name='OpacityCombo' Height='30' FontSize='12'>
                                        <ComboBoxItem Content='100% (Solid - Default)' Tag='100'/>
                                        <ComboBoxItem Content='95% (Subtle Glass)' Tag='95'/>
                                        <ComboBoxItem Content='90% (Translucent)' Tag='90'/>
                                        <ComboBoxItem Content='85% (See-Through)' Tag='85'/>
                                        <ComboBoxItem Content='80% (Overlay Mode)' Tag='80'/>
                                    </ComboBox>
                                </StackPanel>
                            </Grid>

                            <CheckBox x:Name='CompactCardsCheck' Content='Use Compact Feed Cards (tighter spacing to fit more events on screen)'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='Use12HourTimeCheck' Content='Use 12-hour clock format (AM/PM) for live event timestamps'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ShowSchematicCheck' Content='Show Live Telemetry Schematic graphic next to the 5 filter cards'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ShowVitalsStripCheck' Content='Show live CPU / RAM / Battery vitals strip in top status bar'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='ShowVerdictPillsCheck' Content='Show security verdict badges (SAFE / SUSPICIOUS / THREAT) on event cards'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='StartPausedCheck' Content='Start Angel Core Logger in Paused state until manually resumed'
                                      Foreground='#E4E4E7' FontSize='12.3' Margin='0,0,0,8'/>
                            <CheckBox x:Name='RememberBoundsCheck' Content='Remember window size and screen position across relaunches'
                                      Foreground='#E4E4E7' FontSize='12.3'/>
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
                            <CheckBox x:Name='MaskIpCheck' Content='Fully mask IP addresses ([IP MASKED] - zero digits shown) across views and exports'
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
                                <ComboBoxItem Content='Ultra (250 ms)' Tag='250'/>
                                <ComboBoxItem Content='Fast (500 ms)' Tag='500'/>
                                <ComboBoxItem Content='Balanced (900 ms)' Tag='900'/>
                                <ComboBoxItem Content='Eco / Low CPU (2000 ms)' Tag='2000'/>
                                <ComboBoxItem Content='Battery Saver (5000 ms)' Tag='5000'/>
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
                                <ComboBoxItem Content='5000 events (Deep History)' Tag='5000'/>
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
                            <WrapPanel Margin='0,8,0,0'>
                                <Button x:Name='VerdictSafeBtn' Style='{StaticResource DlgDarkBtn}' Content='Set Safe' Foreground='#34D399' Margin='0,0,8,0'/>
                                <Button x:Name='VerdictSuspBtn' Style='{StaticResource DlgDarkBtn}' Content='Set Suspicious' Foreground='#FBBF24' Margin='0,0,8,0'/>
                                <Button x:Name='VerdictThreatBtn' Style='{StaticResource DlgDarkBtn}' Content='Set Threat' Foreground='#F87171' Margin='0,0,8,0'/>
                                <Button x:Name='RemoveVerdictBtn' Style='{StaticResource DlgDarkBtn}' Content='Clear Selected Verdict'/>
                            </WrapPanel>
                        </StackPanel>
                    </Border>

                    <TextBlock Text='IGNORE LIST (FILE NAMES)' Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,8'/>
                    <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                        <StackPanel>
                            <TextBlock Text='This will ignore files with this name in it. Anything containing a word below is never logged or flagged.'
                                       Foreground='#A1A1AA' FontSize='12' TextWrapping='Wrap' Margin='0,0,0,8'/>
                            <Grid Margin='0,0,0,8'>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width='*'/>
                                    <ColumnDefinition Width='Auto'/>
                                </Grid.ColumnDefinitions>
                                <Border Background='#151518' BorderBrush='#303038' BorderThickness='1' CornerRadius='6' Height='32'>
                                    <TextBox x:Name='AddIgnoreBox' Background='Transparent' Foreground='#F4F4F5' CaretBrush='#D5A449'
                                             BorderThickness='0' Padding='10,0' VerticalContentAlignment='Center' FontSize='12.5'
                                             ToolTip='Part of a file name (e.g. template)'/>
                                </Border>
                                <Button x:Name='AddIgnoreBtn' Grid.Column='1' Style='{StaticResource DlgDarkBtn}' Content='+ Add' Margin='8,0,0,0' Padding='12,5'/>
                            </Grid>
                            <ListBox x:Name='IgnoreListBox' Height='100' Background='#151518' Foreground='#E4E4E7' BorderBrush='#2E2E36' BorderThickness='1'
                                     FontFamily='Consolas' FontSize='12'/>
                            <Button x:Name='RemoveIgnoreBtn' Style='{StaticResource DlgDarkBtn}' Content='Remove Selected' HorizontalAlignment='Left' Margin='0,8,0,0'/>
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
            _chkLogCpuSpikes = (CheckBox)root.FindName("ChkLogCpuSpikes");
            _chkLogMemorySpikes = (CheckBox)root.FindName("ChkLogMemorySpikes");
            _chkLogUdpSockets = (CheckBox)root.FindName("ChkLogUdpSockets");
            _chkLogHostsFile = (CheckBox)root.FindName("ChkLogHostsFile");
            _chkLogProxyVpn = (CheckBox)root.FindName("ChkLogProxyVpn");
            _chkLogEnvVar = (CheckBox)root.FindName("ChkLogEnvVar");
            _chkLogLocalUsers = (CheckBox)root.FindName("ChkLogLocalUsers");
            _chkLogRdp = (CheckBox)root.FindName("ChkLogRdp");
            _chkLogSharedFolders = (CheckBox)root.FindName("ChkLogSharedFolders");
            _chkLogRecycleBin = (CheckBox)root.FindName("ChkLogRecycleBin");
            _chkLogRecentDocs = (CheckBox)root.FindName("ChkLogRecentDocs");
            _chkLogPowerPlan = (CheckBox)root.FindName("ChkLogPowerPlan");
            _chkLogSystemTime = (CheckBox)root.FindName("ChkLogSystemTime");
            _chkLogKernelDrivers = (CheckBox)root.FindName("ChkLogKernelDrivers");
            _chkLogCpuEveryPart = (CheckBox)root.FindName("ChkLogCpuEveryPart");
            _chkLogGpuActivity = (CheckBox)root.FindName("ChkLogGpuActivity");
            _chkLogDiskIoActivity = (CheckBox)root.FindName("ChkLogDiskIoActivity");
            _chkLogNetBandwidth = (CheckBox)root.FindName("ChkLogNetBandwidth");
            _chkLogSystemToggles = (CheckBox)root.FindName("ChkLogSystemToggles");
            _chkLogThermalSensors = (CheckBox)root.FindName("ChkLogThermalSensors");
            _chkLogBrowserExt = (CheckBox)root.FindName("ChkLogBrowserExt");
            _chkLogWinCerts = (CheckBox)root.FindName("ChkLogWinCerts");
            _chkLogDefenderExcl = (CheckBox)root.FindName("ChkLogDefenderExcl");
            _chkLogUac = (CheckBox)root.FindName("ChkLogUac");
            _chkLogMappedDrives = (CheckBox)root.FindName("ChkLogMappedDrives");
            _chkLogArpLan = (CheckBox)root.FindName("ChkLogArpLan");
            _chkLogWinFeatures = (CheckBox)root.FindName("ChkLogWinFeatures");
            _chkLogComPorts = (CheckBox)root.FindName("ChkLogComPorts");
            _chkLogFonts = (CheckBox)root.FindName("ChkLogFonts");
            _chkLogAccessibility = (CheckBox)root.FindName("ChkLogAccessibility");
            _chkLogVms = (CheckBox)root.FindName("ChkLogVms");
            _chkLogCrashDumps = (CheckBox)root.FindName("ChkLogCrashDumps");
            _chkLogStoreApps = (CheckBox)root.FindName("ChkLogStoreApps");
            _chkLogTcpStates = (CheckBox)root.FindName("ChkLogTcpStates");

            _allModuleChecks = new[]
            {
                _chkLogCpuEveryPart, _chkLogCpuSpikes, _chkLogMemorySpikes, _chkLogGpuActivity, _chkLogDiskIoActivity, _chkLogThermalSensors,
                _chkLogHidden, _chkLogApps, _chkLogInstalledApps, _chkLogStoreApps, _chkLogVms, _chkLogCrashDumps,
                _chkLogNetBandwidth, _chkLogNetwork, _chkLogUdpSockets, _chkLogTcpStates, _chkLogListening, _chkLogDns, _chkLogWifi, _chkLogArpLan, _chkLogProxyVpn, _chkLogHostsFile, _chkLogFirewall, _chkLogSharedFolders, _chkLogMappedDrives,
                _chkLogBattery, _chkLogPowerSleep, _chkLogPowerPlan, _chkLogUsb, _chkLogDrives, _chkLogComPorts, _chkLogAudioBt, _chkLogDisplay, _chkLogPrinters,
                _chkLogBrowserExt, _chkLogClipboard, _chkLogNotifications, _chkLogDownloads, _chkLogUserFiles, _chkLogFileDrops, _chkLogRecycleBin, _chkLogRecentDocs, _chkLogFonts,
                _chkLogSystemToggles, _chkLogAccessibility, _chkLogDefender, _chkLogDefenderExcl, _chkLogWinCerts, _chkLogUac, _chkLogPrivacy, _chkLogStartup, _chkLogTasks, _chkLogServices, _chkLogKernelDrivers, _chkLogWinFeatures, _chkLogLocalUsers, _chkLogRdp, _chkLogEnvVar, _chkLogSystemTime, _chkLogWinUpdates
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
                _chkLogUdpSockets.IsChecked = true;
                _chkLogTcpStates.IsChecked = true;
                _chkLogListening.IsChecked = true;
                _chkLogDns.IsChecked = true;
                _chkLogWifi.IsChecked = true;
                _chkLogArpLan.IsChecked = true;
                _chkLogProxyVpn.IsChecked = true;
                _chkLogHostsFile.IsChecked = true;
                _chkLogFirewall.IsChecked = true;
                _chkLogSharedFolders.IsChecked = true;
                _chkLogMappedDrives.IsChecked = true;
                _chkLogBrowserExt.IsChecked = true;
                _chkLogDefender.IsChecked = true;
                _chkLogDefenderExcl.IsChecked = true;
                _chkLogWinCerts.IsChecked = true;
                _chkLogUac.IsChecked = true;
                _chkLogPrivacy.IsChecked = true;
                _chkLogClipboard.IsChecked = true;
                _chkLogNotifications.IsChecked = true;
                _chkLogFileDrops.IsChecked = true;
                _chkLogStartup.IsChecked = true;
                _chkLogRdp.IsChecked = true;
                _chkLogLocalUsers.IsChecked = true;
                UpdateModulesSummaryText();
            };
            ((Button)root.FindName("PresetMinimalBtn")).Click += (s, e) =>
            {
                SetAllModules(false);
                _chkLogApps.IsChecked = true;
                _chkLogPrivacy.IsChecked = true;
                _chkLogBattery.IsChecked = true;
                _chkLogDefender.IsChecked = true;
                _chkLogDefenderExcl.IsChecked = true;
                _chkLogWinCerts.IsChecked = true;
                _chkLogFirewall.IsChecked = true;
                _chkLogHostsFile.IsChecked = true;
                _chkLogFileDrops.IsChecked = true;
                _chkLogStartup.IsChecked = true;
                UpdateModulesSummaryText();
            };

            _batteryIntervalCombo = (ComboBox)root.FindName("BatteryIntervalCombo");
            _enableSecurityNotifCheck = (CheckBox)root.FindName("EnableSecurityNotifCheck");
            _autoDismissSecurityNotifCheck = (CheckBox)root.FindName("AutoDismissSecurityNotifCheck");

            // Schedule, Automation & Display controls
            _autoPauseResumeCheck = (CheckBox)root.FindName("AutoPauseResumeCheck");
            _autoRunMinCombo = (ComboBox)root.FindName("AutoRunMinCombo");
            _autoPauseMinCombo = (ComboBox)root.FindName("AutoPauseMinCombo");
            _autoPauseLowBatteryCheck = (CheckBox)root.FindName("AutoPauseLowBatteryCheck");
            _autoClearCombo = (ComboBox)root.FindName("AutoClearCombo");
            _quietHoursCheck = (CheckBox)root.FindName("QuietHoursCheck");
            _quietStartCombo = (ComboBox)root.FindName("QuietStartCombo");
            _quietEndCombo = (ComboBox)root.FindName("QuietEndCombo");

            _accentThemeCombo = (ComboBox)root.FindName("AccentThemeCombo");
            _opacityCombo = (ComboBox)root.FindName("OpacityCombo");
            _compactCardsCheck = (CheckBox)root.FindName("CompactCardsCheck");
            _use12HourTimeCheck = (CheckBox)root.FindName("Use12HourTimeCheck");
            _showSchematicCheck = (CheckBox)root.FindName("ShowSchematicCheck");
            _showVitalsStripCheck = (CheckBox)root.FindName("ShowVitalsStripCheck");
            _showVerdictPillsCheck = (CheckBox)root.FindName("ShowVerdictPillsCheck");
            _startPausedCheck = (CheckBox)root.FindName("StartPausedCheck");
            _rememberBoundsCheck = (CheckBox)root.FindName("RememberBoundsCheck");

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

            Action<string> setSelectedVerdict = verdict =>
            {
                if (_verdictsListBox.SelectedItem == null) return;
                string sel = _verdictsListBox.SelectedItem.ToString();
                int sep = sel.IndexOf(" -> ");
                if (sep <= 0) return;
                string procKey = sel.Substring(0, sep).Trim();
                _settings.ProcessVerdicts[procKey] = verdict;
                int idx = _verdictsListBox.Items.IndexOf(sel);
                _verdictsListBox.Items[idx] = string.Format("{0} -> {1}", procKey, verdict);
                _verdictsListBox.SelectedIndex = idx;
            };
            ((Button)root.FindName("VerdictSafeBtn")).Click += (s, e) => setSelectedVerdict("SAFE");
            ((Button)root.FindName("VerdictSuspBtn")).Click += (s, e) => setSelectedVerdict("SUSPICIOUS");
            ((Button)root.FindName("VerdictThreatBtn")).Click += (s, e) => setSelectedVerdict("THREAT");

            _ignoreListBox = (ListBox)root.FindName("IgnoreListBox");
            _addIgnoreBox = (TextBox)root.FindName("AddIgnoreBox");
            ((Button)root.FindName("AddIgnoreBtn")).Click += (s, e) =>
            {
                string val = (_addIgnoreBox.Text ?? "").Trim();
                if (string.IsNullOrEmpty(val)) return;
                foreach (object it in _ignoreListBox.Items)
                    if (it.ToString().Equals(val, StringComparison.OrdinalIgnoreCase)) { _addIgnoreBox.Text = ""; return; }
                _ignoreListBox.Items.Add(val);
                _addIgnoreBox.Text = "";
            };
            ((Button)root.FindName("RemoveIgnoreBtn")).Click += (s, e) =>
            {
                if (_ignoreListBox.SelectedItem != null) _ignoreListBox.Items.Remove(_ignoreListBox.SelectedItem);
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
            _modulesSummaryText.Text = string.Format("{0} of {1} Logging Switches ON", count, _allModuleChecks.Length);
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
            _chkLogCpuSpikes.IsChecked = _settings.LogCpuSpikes;
            _chkLogMemorySpikes.IsChecked = _settings.LogMemorySpikes;
            _chkLogUdpSockets.IsChecked = _settings.LogUdpSockets;
            _chkLogHostsFile.IsChecked = _settings.LogHostsFileChanges;
            _chkLogProxyVpn.IsChecked = _settings.LogProxyVpnChanges;
            _chkLogEnvVar.IsChecked = _settings.LogEnvVarChanges;
            _chkLogLocalUsers.IsChecked = _settings.LogLocalUsersGroups;
            _chkLogRdp.IsChecked = _settings.LogRemoteDesktopSessions;
            _chkLogSharedFolders.IsChecked = _settings.LogSharedFolders;
            _chkLogRecycleBin.IsChecked = _settings.LogRecycleBinActivity;
            _chkLogRecentDocs.IsChecked = _settings.LogRecentDocsActivity;
            _chkLogPowerPlan.IsChecked = _settings.LogPowerPlanChanges;
            _chkLogSystemTime.IsChecked = _settings.LogSystemTimeChanges;
            _chkLogKernelDrivers.IsChecked = _settings.LogKernelDrivers;
            _chkLogCpuEveryPart.IsChecked = _settings.LogCpuEveryPart;
            _chkLogGpuActivity.IsChecked = _settings.LogGpuActivity;
            _chkLogDiskIoActivity.IsChecked = _settings.LogDiskIoActivity;
            _chkLogNetBandwidth.IsChecked = _settings.LogNetBandwidth;
            _chkLogSystemToggles.IsChecked = _settings.LogSystemToggles;
            _chkLogThermalSensors.IsChecked = _settings.LogThermalSensors;
            _chkLogBrowserExt.IsChecked = _settings.LogBrowserExtensions;
            _chkLogWinCerts.IsChecked = _settings.LogWindowsCertificates;
            _chkLogDefenderExcl.IsChecked = _settings.LogDefenderExclusions;
            _chkLogUac.IsChecked = _settings.LogUacElevationEvents;
            _chkLogMappedDrives.IsChecked = _settings.LogMappedNetworkDrives;
            _chkLogArpLan.IsChecked = _settings.LogArpNeighborTable;
            _chkLogWinFeatures.IsChecked = _settings.LogWindowsFeatures;
            _chkLogComPorts.IsChecked = _settings.LogComPortSerial;
            _chkLogFonts.IsChecked = _settings.LogFontsInstalled;
            _chkLogAccessibility.IsChecked = _settings.LogAccessibilityTools;
            _chkLogVms.IsChecked = _settings.LogVirtualMachines;
            _chkLogCrashDumps.IsChecked = _settings.LogAppCrashDumps;
            _chkLogStoreApps.IsChecked = _settings.LogWindowsStoreApps;
            _chkLogTcpStates.IsChecked = _settings.LogActiveTcpStates;
            UpdateModulesSummaryText();

            SelectComboByTag(_batteryIntervalCombo, _settings.BatteryIntervalMinutes.ToString(), 1);
            _enableSecurityNotifCheck.IsChecked = _settings.EnableSecurityNotifications;
            _autoDismissSecurityNotifCheck.IsChecked = _settings.AutoDismissSecurityNotifications;

            _autoPauseResumeCheck.IsChecked = _settings.AutoPauseResumeEnabled;
            SelectComboByTag(_autoRunMinCombo, _settings.AutoRunMinutes.ToString(), 3);
            SelectComboByTag(_autoPauseMinCombo, _settings.AutoPauseMinutes.ToString(), 1);
            _autoPauseLowBatteryCheck.IsChecked = _settings.AutoPauseOnLowBattery;
            SelectComboByTag(_autoClearCombo, _settings.AutoClearMinutes.ToString(), 0);
            _quietHoursCheck.IsChecked = _settings.QuietHoursEnabled;
            SelectComboByTag(_quietStartCombo, _settings.QuietStartHour.ToString(), 2);
            SelectComboByTag(_quietEndCombo, _settings.QuietEndHour.ToString(), 2);

            SelectComboByTag(_accentThemeCombo, string.IsNullOrEmpty(_settings.AccentTheme) ? "#D5A449" : _settings.AccentTheme, 0);
            SelectComboByTag(_opacityCombo, _settings.WindowOpacityPercent.ToString(), 0);
            _compactCardsCheck.IsChecked = _settings.CompactCards;
            _use12HourTimeCheck.IsChecked = _settings.Use12HourTime;
            _showSchematicCheck.IsChecked = _settings.ShowSchematicCanvas;
            _showVitalsStripCheck.IsChecked = _settings.ShowVitalsStrip;
            _showVerdictPillsCheck.IsChecked = _settings.ShowVerdictPills;
            _startPausedCheck.IsChecked = _settings.StartPaused;
            _rememberBoundsCheck.IsChecked = _settings.RememberWindowBounds;

            _startWithWindowsCheck.IsChecked = _settings.StartWithWindows;
            _startMinCheck.IsChecked = _settings.StartMinimizedToTray;
            _closeToTrayCheck.IsChecked = _settings.MinimizeToTrayOnClose;
            _alwaysOnTopCheck.IsChecked = _settings.AlwaysOnTop;
            _maskIpCheck.IsChecked = _settings.MaskIp;
            _deepHiddenCheck.IsChecked = _settings.DeepHiddenMode;
            _autoCheckUpdatesCheck.IsChecked = _settings.AutoCheckUpdates;

            SelectComboByTag(_pollSpeedCombo, _settings.PollIntervalMs.ToString(), 2);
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

            _ignoreListBox.Items.Clear();
            if (_settings.IgnoreFileNames != null)
            {
                foreach (string frag in _settings.IgnoreFileNames)
                {
                    _ignoreListBox.Items.Add(frag);
                }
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
            dst.LogCpuSpikes = src.LogCpuSpikes;
            dst.LogMemorySpikes = src.LogMemorySpikes;
            dst.LogUdpSockets = src.LogUdpSockets;
            dst.LogHostsFileChanges = src.LogHostsFileChanges;
            dst.LogProxyVpnChanges = src.LogProxyVpnChanges;
            dst.LogEnvVarChanges = src.LogEnvVarChanges;
            dst.LogLocalUsersGroups = src.LogLocalUsersGroups;
            dst.LogRemoteDesktopSessions = src.LogRemoteDesktopSessions;
            dst.LogSharedFolders = src.LogSharedFolders;
            dst.LogRecycleBinActivity = src.LogRecycleBinActivity;
            dst.LogRecentDocsActivity = src.LogRecentDocsActivity;
            dst.LogPowerPlanChanges = src.LogPowerPlanChanges;
            dst.LogSystemTimeChanges = src.LogSystemTimeChanges;
            dst.LogKernelDrivers = src.LogKernelDrivers;
            dst.LogCpuEveryPart = src.LogCpuEveryPart;
            dst.LogGpuActivity = src.LogGpuActivity;
            dst.LogDiskIoActivity = src.LogDiskIoActivity;
            dst.LogNetBandwidth = src.LogNetBandwidth;
            dst.LogSystemToggles = src.LogSystemToggles;
            dst.LogThermalSensors = src.LogThermalSensors;
            dst.LogBrowserExtensions = src.LogBrowserExtensions;
            dst.LogWindowsCertificates = src.LogWindowsCertificates;
            dst.LogDefenderExclusions = src.LogDefenderExclusions;
            dst.LogUacElevationEvents = src.LogUacElevationEvents;
            dst.LogMappedNetworkDrives = src.LogMappedNetworkDrives;
            dst.LogArpNeighborTable = src.LogArpNeighborTable;
            dst.LogWindowsFeatures = src.LogWindowsFeatures;
            dst.LogComPortSerial = src.LogComPortSerial;
            dst.LogFontsInstalled = src.LogFontsInstalled;
            dst.LogAccessibilityTools = src.LogAccessibilityTools;
            dst.LogVirtualMachines = src.LogVirtualMachines;
            dst.LogAppCrashDumps = src.LogAppCrashDumps;
            dst.LogWindowsStoreApps = src.LogWindowsStoreApps;
            dst.LogActiveTcpStates = src.LogActiveTcpStates;
            dst.BatteryIntervalMinutes = src.BatteryIntervalMinutes;
            dst.AutoPauseResumeEnabled = src.AutoPauseResumeEnabled;
            dst.AutoRunMinutes = src.AutoRunMinutes;
            dst.AutoPauseMinutes = src.AutoPauseMinutes;
            dst.AutoPauseOnLowBattery = src.AutoPauseOnLowBattery;
            dst.AutoClearMinutes = src.AutoClearMinutes;
            dst.QuietHoursEnabled = src.QuietHoursEnabled;
            dst.QuietStartHour = src.QuietStartHour;
            dst.QuietEndHour = src.QuietEndHour;
            dst.EnableSecurityNotifications = src.EnableSecurityNotifications;
            dst.AutoDismissSecurityNotifications = src.AutoDismissSecurityNotifications;
            dst.AccentTheme = src.AccentTheme;
            dst.WindowOpacityPercent = src.WindowOpacityPercent;
            dst.CompactCards = src.CompactCards;
            dst.Use12HourTime = src.Use12HourTime;
            dst.ShowSchematicCanvas = src.ShowSchematicCanvas;
            dst.ShowVitalsStrip = src.ShowVitalsStrip;
            dst.ShowVerdictPills = src.ShowVerdictPills;
            dst.StartPaused = src.StartPaused;
            dst.RememberWindowBounds = src.RememberWindowBounds;
            dst.WindowWidth = src.WindowWidth;
            dst.WindowHeight = src.WindowHeight;
            dst.WindowLeft = src.WindowLeft;
            dst.WindowTop = src.WindowTop;
            dst.ProcessVerdicts = new Dictionary<string, string>(src.ProcessVerdicts ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            dst.ExcludedProcesses = new List<string>(src.ExcludedProcesses ?? new List<string>());
            dst.IgnoreFileNames = new List<string>(src.IgnoreFileNames ?? AppSettings.DefaultIgnoreFileNames());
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

        private static string ReadComboTagString(ComboBox combo, string fallback)
        {
            ComboBoxItem item = combo.SelectedItem as ComboBoxItem;
            if (item != null && item.Tag != null)
            {
                string val = Convert.ToString(item.Tag);
                if (!string.IsNullOrEmpty(val)) return val;
            }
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
            _settings.LogCpuSpikes = _chkLogCpuSpikes.IsChecked == true;
            _settings.LogMemorySpikes = _chkLogMemorySpikes.IsChecked == true;
            _settings.LogUdpSockets = _chkLogUdpSockets.IsChecked == true;
            _settings.LogHostsFileChanges = _chkLogHostsFile.IsChecked == true;
            _settings.LogProxyVpnChanges = _chkLogProxyVpn.IsChecked == true;
            _settings.LogEnvVarChanges = _chkLogEnvVar.IsChecked == true;
            _settings.LogLocalUsersGroups = _chkLogLocalUsers.IsChecked == true;
            _settings.LogRemoteDesktopSessions = _chkLogRdp.IsChecked == true;
            _settings.LogSharedFolders = _chkLogSharedFolders.IsChecked == true;
            _settings.LogRecycleBinActivity = _chkLogRecycleBin.IsChecked == true;
            _settings.LogRecentDocsActivity = _chkLogRecentDocs.IsChecked == true;
            _settings.LogPowerPlanChanges = _chkLogPowerPlan.IsChecked == true;
            _settings.LogSystemTimeChanges = _chkLogSystemTime.IsChecked == true;
            _settings.LogKernelDrivers = _chkLogKernelDrivers.IsChecked == true;
            _settings.LogCpuEveryPart = _chkLogCpuEveryPart.IsChecked == true;
            _settings.LogGpuActivity = _chkLogGpuActivity.IsChecked == true;
            _settings.LogDiskIoActivity = _chkLogDiskIoActivity.IsChecked == true;
            _settings.LogNetBandwidth = _chkLogNetBandwidth.IsChecked == true;
            _settings.LogSystemToggles = _chkLogSystemToggles.IsChecked == true;
            _settings.LogThermalSensors = _chkLogThermalSensors.IsChecked == true;
            _settings.LogBrowserExtensions = _chkLogBrowserExt.IsChecked == true;
            _settings.LogWindowsCertificates = _chkLogWinCerts.IsChecked == true;
            _settings.LogDefenderExclusions = _chkLogDefenderExcl.IsChecked == true;
            _settings.LogUacElevationEvents = _chkLogUac.IsChecked == true;
            _settings.LogMappedNetworkDrives = _chkLogMappedDrives.IsChecked == true;
            _settings.LogArpNeighborTable = _chkLogArpLan.IsChecked == true;
            _settings.LogWindowsFeatures = _chkLogWinFeatures.IsChecked == true;
            _settings.LogComPortSerial = _chkLogComPorts.IsChecked == true;
            _settings.LogFontsInstalled = _chkLogFonts.IsChecked == true;
            _settings.LogAccessibilityTools = _chkLogAccessibility.IsChecked == true;
            _settings.LogVirtualMachines = _chkLogVms.IsChecked == true;
            _settings.LogAppCrashDumps = _chkLogCrashDumps.IsChecked == true;
            _settings.LogWindowsStoreApps = _chkLogStoreApps.IsChecked == true;
            _settings.LogActiveTcpStates = _chkLogTcpStates.IsChecked == true;

            _settings.BatteryIntervalMinutes = ReadComboTagInt(_batteryIntervalCombo, 5);
            _settings.EnableSecurityNotifications = _enableSecurityNotifCheck.IsChecked == true;
            _settings.AutoDismissSecurityNotifications = _autoDismissSecurityNotifCheck.IsChecked == true;
            _settings.AutoPauseResumeEnabled = _autoPauseResumeCheck.IsChecked == true;
            _settings.AutoRunMinutes = ReadComboTagInt(_autoRunMinCombo, 10);
            _settings.AutoPauseMinutes = ReadComboTagInt(_autoPauseMinCombo, 2);
            _settings.AutoPauseOnLowBattery = _autoPauseLowBatteryCheck.IsChecked == true;
            _settings.AutoClearMinutes = ReadComboTagInt(_autoClearCombo, 0);
            _settings.QuietHoursEnabled = _quietHoursCheck.IsChecked == true;
            _settings.QuietStartHour = ReadComboTagInt(_quietStartCombo, 22);
            _settings.QuietEndHour = ReadComboTagInt(_quietEndCombo, 7);

            _settings.AccentTheme = ReadComboTagString(_accentThemeCombo, "#D5A449");
            _settings.WindowOpacityPercent = ReadComboTagInt(_opacityCombo, 100);
            _settings.CompactCards = _compactCardsCheck.IsChecked == true;
            _settings.Use12HourTime = _use12HourTimeCheck.IsChecked == true;
            _settings.ShowSchematicCanvas = _showSchematicCheck.IsChecked == true;
            _settings.ShowVitalsStrip = _showVitalsStripCheck.IsChecked == true;
            _settings.ShowVerdictPills = _showVerdictPillsCheck.IsChecked == true;
            _settings.StartPaused = _startPausedCheck.IsChecked == true;
            _settings.RememberWindowBounds = _rememberBoundsCheck.IsChecked == true;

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

            List<string> ignored = new List<string>();
            foreach (object item in _ignoreListBox.Items)
            {
                ignored.Add(item.ToString());
            }
            _settings.IgnoreFileNames = ignored;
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
