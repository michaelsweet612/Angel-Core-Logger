using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public class EventInspectorDialog : Window
    {
        private readonly ActivityEventItem _item;
        private readonly Action<string> _onMuteProcess;
        private readonly Action<ActivityEventItem> _onExportEventPdf;
        private readonly Action<string, string> _onSetVerdict;

        private Border _verdictBanner;
        private TextBlock _verdictTitleText;
        private TextBlock _verdictReasonText;

        public EventInspectorDialog(Window owner, ActivityEventItem item,
            Action<string> onMuteProcess, Action<ActivityEventItem> onExportEventPdf,
            Action<string, string> onSetVerdict)
        {
            this.Owner = owner;
            _item = item;
            _onMuteProcess = onMuteProcess;
            _onExportEventPdf = onExportEventPdf;
            _onSetVerdict = onSetVerdict;

            this.Title = "Event Inspector - " + (item.Badge ?? "X-Ray Details");
            Rect wa = SystemParameters.WorkArea;
            this.Width = Math.Min(640, Math.Max(460, wa.Width - 60));
            this.Height = Math.Min(650, Math.Max(460, wa.Height - 60));
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.FontFamily = new FontFamily("Segoe UI");

            BuildLayout();
        }

        private void BuildLayout()
        {
            string xaml = @"
<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        CornerRadius='10' Background='#1A1A1E' BorderBrush='#383844' BorderThickness='1.5' ClipToBounds='True'>
    <Border.Resources>
        <Style x:Key='InspDarkBtn' TargetType='Button'>
            <Setter Property='Background' Value='#26262D'/>
            <Setter Property='Foreground' Value='#E4E4E7'/>
            <Setter Property='BorderBrush' Value='#383844'/>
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
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
        <Style x:Key='InspGoldBtn' TargetType='Button'>
            <Setter Property='Background' Value='#D5A449'/>
            <Setter Property='Foreground' Value='#161618'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='FontSize' Value='12'/>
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
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Border.Resources>

    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height='44'/>
            <RowDefinition Height='*'/>
            <RowDefinition Height='56'/>
        </Grid.RowDefinitions>

        <Border x:Name='InspHeader' Grid.Row='0' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,0,0,1' Padding='16,0'>
            <Grid>
                <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                    <TextBlock Text='EVENT INSPECTOR' Foreground='#F4F4F5' FontSize='13' FontWeight='Bold' FontFamily='Consolas' VerticalAlignment='Center'/>
                    <TextBlock Text='  •  X-RAY &amp; SECURITY VERDICT' Foreground='#D5A449' FontSize='11' FontWeight='Bold' FontFamily='Consolas' VerticalAlignment='Center'/>
                </StackPanel>
                <Button x:Name='InspCloseX' Content='✕' Width='32' Height='28' HorizontalAlignment='Right' VerticalAlignment='Center'
                        Background='Transparent' Foreground='#A1A1AA' BorderThickness='0' Cursor='Hand' FontSize='13'/>
            </Grid>
        </Border>

        <ScrollViewer Grid.Row='1' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled' Padding='18,14'>
            <StackPanel>
                <!-- SECURITY ASSESSMENT BANNER -->
                <Border x:Name='VerdictBanner' Background='#162E28' BorderBrush='#10B981' BorderThickness='1' CornerRadius='8' Padding='13,10' Margin='0,0,0,12'>
                    <StackPanel>
                        <TextBlock x:Name='VerdictTitleText' Text='SECURITY ASSESSMENT: ✓ GOOD' FontSize='11.5' FontWeight='Bold' FontFamily='Consolas' Foreground='#34D399'/>
                        <TextBlock x:Name='VerdictReasonText' Text='No suspicious indicators detected.' FontSize='12' Foreground='#E4E4E7' TextWrapping='Wrap' Margin='0,3,0,8'/>
                        <WrapPanel>
                            <Button x:Name='MarkSafeBtn' Style='{StaticResource InspDarkBtn}' Content='✓ Mark Safe (Leave Alone)' Foreground='#34D399' Margin='0,0,6,4'
                                    ToolTip='Remember this app as Safe/Clear across launches and never show security alerts for it again'/>
                            <Button x:Name='MarkSuspiciousBtn' Style='{StaticResource InspDarkBtn}' Content='⚠ Mark Suspicious (Watch)' Foreground='#FBBF24' Margin='0,0,6,4'
                                    ToolTip='Remember this app as Suspicious for ongoing monitoring across launches without terminating it'/>
                            <Button x:Name='MarkThreatBtn' Style='{StaticResource InspDarkBtn}' Content='✖ Mark as Threat' Foreground='#F87171' Margin='0,0,0,4'
                                    ToolTip='Remember this app as a Threat across launches'/>
                        </WrapPanel>
                    </StackPanel>
                </Border>

                <Border Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,12' Margin='0,0,0,14'>
                    <StackPanel>
                        <Grid Margin='0,0,0,8'>
                            <Border x:Name='InspBadgePill' Background='#2A2A32' CornerRadius='5' Padding='8,4' HorizontalAlignment='Left'>
                                <TextBlock x:Name='InspBadgeText' Text='EVENT' FontSize='10.5' FontWeight='Bold' FontFamily='Consolas' Foreground='#F4F4F5'/>
                            </Border>
                            <TextBlock x:Name='InspTimeText' Text='00:00:00' FontSize='11.5' FontFamily='Consolas' Foreground='#A1A1AA' HorizontalAlignment='Right' VerticalAlignment='Center'/>
                        </Grid>

                        <TextBlock x:Name='InspTrustText' Text='✓ Publisher' FontSize='12' FontWeight='SemiBold' Foreground='#34D399' Margin='0,0,0,6'/>
                        <TextBlock x:Name='InspTitleText' Text='' FontSize='15' FontWeight='SemiBold' Foreground='#F4F4F5' TextWrapping='Wrap' Margin='0,0,0,5'/>
                        <TextBlock x:Name='InspSubtitleText' Text='' FontSize='12.5' Foreground='#A1A1AA' TextWrapping='Wrap'/>
                    </StackPanel>
                </Border>

                <TextBlock Text='PARENT &amp; PROCESS CHAIN' FontSize='10' FontWeight='Bold' Foreground='#D5A449' Margin='0,0,0,4'/>
                <Border Background='#141418' BorderBrush='#282830' BorderThickness='1' CornerRadius='6' Padding='10,8' Margin='0,0,0,11'>
                    <TextBlock x:Name='InspParentText' Text='—' FontSize='11.5' FontFamily='Consolas' Foreground='#D4D4D8' TextWrapping='Wrap'/>
                </Border>

                <TextBlock Text='EXECUTABLE / FILE PATH' FontSize='10' FontWeight='Bold' Foreground='#D5A449' Margin='0,0,0,4'/>
                <Border Background='#141418' BorderBrush='#282830' BorderThickness='1' CornerRadius='6' Padding='10,8' Margin='0,0,0,11'>
                    <TextBlock x:Name='InspPathText' Text='—' FontSize='11.5' FontFamily='Consolas' Foreground='#D4D4D8' TextWrapping='Wrap'/>
                </Border>

                <TextBlock Text='NETWORK ENDPOINT / HOST' FontSize='10' FontWeight='Bold' Foreground='#D5A449' Margin='0,0,0,4'/>
                <Border Background='#141418' BorderBrush='#282830' BorderThickness='1' CornerRadius='6' Padding='10,8' Margin='0,0,0,11'>
                    <TextBlock x:Name='InspEndpointText' Text='—' FontSize='11.5' FontFamily='Consolas' Foreground='#34D399' TextWrapping='Wrap'/>
                </Border>

                <TextBlock Text='COMMAND LINE / DECODED SCRIPT' FontSize='10' FontWeight='Bold' Foreground='#D5A449' Margin='0,0,0,4'/>
                <Border Background='#141418' BorderBrush='#282830' BorderThickness='1' CornerRadius='6' Padding='9,7' Margin='0,0,0,14'>
                    <TextBox x:Name='InspCmdBox' Text='—' IsReadOnly='True' TextWrapping='Wrap' Background='Transparent'
                             Foreground='#E4E4E7' BorderThickness='0' FontSize='11.5' FontFamily='Consolas' MaxHeight='130' VerticalScrollBarVisibility='Auto'/>
                </Border>

                <TextBlock Text='QUICK ACTIONS' FontSize='10' FontWeight='Bold' Foreground='#D5A449' Margin='0,0,0,6'/>
                <WrapPanel>
                    <Button x:Name='InspOpenLocBtn' Style='{StaticResource InspDarkBtn}' Content='Open File Folder' Margin='0,0,8,8'/>
                    <Button x:Name='InspCopyBtn' Style='{StaticResource InspDarkBtn}' Content='Copy Report' Margin='0,0,8,8'/>
                    <Button x:Name='InspPdfBtn' Style='{StaticResource InspGoldBtn}' Content='Save as PDF' Margin='0,0,8,8'/>
                    <Button x:Name='InspMuteBtn' Style='{StaticResource InspDarkBtn}' Content='Mute Process' Margin='0,0,8,8'/>
                    <Button x:Name='InspKillBtn' Style='{StaticResource InspDarkBtn}' Content='End Process' Foreground='#F87171' Margin='0,0,0,8'/>
                </WrapPanel>
            </StackPanel>
        </ScrollViewer>

        <Border Grid.Row='2' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,1,0,0' Padding='18,0'>
            <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                <Button x:Name='InspCloseBtn' Style='{StaticResource InspDarkBtn}' Content='Close'/>
            </StackPanel>
        </Border>
    </Grid>
</Border>";

            Border root = (Border)XamlReader.Parse(xaml);
            this.Content = root;

            Border hdr = (Border)root.FindName("InspHeader");
            hdr.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };

            ((Button)root.FindName("InspCloseX")).Click += (s, e) => this.Close();
            ((Button)root.FindName("InspCloseBtn")).Click += (s, e) => this.Close();

            _verdictBanner = (Border)root.FindName("VerdictBanner");
            _verdictTitleText = (TextBlock)root.FindName("VerdictTitleText");
            _verdictReasonText = (TextBlock)root.FindName("VerdictReasonText");
            Button markSafeBtn = (Button)root.FindName("MarkSafeBtn");
            Button markSuspBtn = (Button)root.FindName("MarkSuspiciousBtn");
            Button markThreatBtn = (Button)root.FindName("MarkThreatBtn");

            Border badgePill = (Border)root.FindName("InspBadgePill");
            TextBlock badgeText = (TextBlock)root.FindName("InspBadgeText");
            TextBlock timeText = (TextBlock)root.FindName("InspTimeText");
            TextBlock trustText = (TextBlock)root.FindName("InspTrustText");
            TextBlock titleText = (TextBlock)root.FindName("InspTitleText");
            TextBlock subtitleText = (TextBlock)root.FindName("InspSubtitleText");
            TextBlock parentText = (TextBlock)root.FindName("InspParentText");
            TextBlock pathText = (TextBlock)root.FindName("InspPathText");
            TextBlock endpointText = (TextBlock)root.FindName("InspEndpointText");
            TextBox cmdBox = (TextBox)root.FindName("InspCmdBox");

            Button openLocBtn = (Button)root.FindName("InspOpenLocBtn");
            Button copyBtn = (Button)root.FindName("InspCopyBtn");
            Button pdfBtn = (Button)root.FindName("InspPdfBtn");
            Button muteBtn = (Button)root.FindName("InspMuteBtn");
            Button killBtn = (Button)root.FindName("InspKillBtn");

            RefreshVerdictBanner();

            bool hasProc = !string.IsNullOrEmpty(_item.ProcessName);
            markSafeBtn.IsEnabled = hasProc;
            markSuspBtn.IsEnabled = hasProc;
            markThreatBtn.IsEnabled = hasProc;
            if (!hasProc)
            {
                markSafeBtn.Opacity = markSuspBtn.Opacity = markThreatBtn.Opacity = 0.42;
            }

            markSafeBtn.Click += (s, e) =>
            {
                if (_onSetVerdict != null && hasProc)
                {
                    _onSetVerdict(_item.ProcessName, "SAFE");
                    RefreshVerdictBanner();
                }
            };
            markSuspBtn.Click += (s, e) =>
            {
                if (_onSetVerdict != null && hasProc)
                {
                    _onSetVerdict(_item.ProcessName, "SUSPICIOUS");
                    RefreshVerdictBanner();
                }
            };
            markThreatBtn.Click += (s, e) =>
            {
                if (_onSetVerdict != null && hasProc)
                {
                    _onSetVerdict(_item.ProcessName, "THREAT");
                    RefreshVerdictBanner();
                }
            };

            badgePill.Background = _item.BadgeBackground ?? ProcessActionHelper.MakeFrozenBrush("#2A2A32");
            badgeText.Text = _item.Badge ?? "EVENT";
            badgeText.Foreground = _item.BadgeForeground ?? ProcessActionHelper.MakeFrozenBrush("#F4F4F5");
            timeText.Text = string.IsNullOrEmpty(_item.FullTime) ? _item.Time : _item.FullTime;

            trustText.Text = string.IsNullOrEmpty(_item.TrustText) ? "System Telemetry Event" : _item.TrustText;
            trustText.Foreground = _item.TrustBrush ?? ProcessActionHelper.MakeFrozenBrush("#A1A1AA");

            titleText.Text = _item.Title ?? "";
            subtitleText.Text = _item.Subtitle ?? "";
            parentText.Text = string.IsNullOrEmpty(_item.ParentChain) ? (_item.Pid > 0 ? string.Format("PID {0}", _item.Pid) : "N/A") : _item.ParentChain;
            pathText.Text = string.IsNullOrEmpty(_item.ProcessPath) ? "Protected / Not Applicable" : _item.ProcessPath;
            endpointText.Text = string.IsNullOrEmpty(_item.EndpointDisplay) ? "No external network endpoint" : _item.EndpointDisplay;
            cmdBox.Text = string.IsNullOrEmpty(_item.CommandLine) ? (_item.Details ?? "—") : IpPrivacyHelper.ApplyIpMask(_item.CommandLine, _item.MaskIp);

            bool hasPath = !string.IsNullOrEmpty(_item.ProcessPath);
            bool canMute = hasProc && !_item.ProcessName.StartsWith("AngelSystemLoggerPro", StringComparison.OrdinalIgnoreCase);
            bool canKill = _item.Pid > 4 && canMute && _item.Badge != "BG EXIT" && _item.Badge != "APP CLOSED";

            openLocBtn.IsEnabled = hasPath;
            openLocBtn.Opacity = hasPath ? 1.0 : 0.42;
            muteBtn.IsEnabled = canMute;
            muteBtn.Opacity = canMute ? 1.0 : 0.42;
            killBtn.IsEnabled = canKill;
            killBtn.Opacity = canKill ? 1.0 : 0.42;

            openLocBtn.Click += (s, e) => ProcessActionHelper.OpenFileLocation(_item.ProcessPath);
            copyBtn.Click += (s, e) => CopyReportToClipboard();
            pdfBtn.Click += (s, e) =>
            {
                if (_onExportEventPdf != null) _onExportEventPdf(_item);
            };
            muteBtn.Click += (s, e) =>
            {
                if (_onMuteProcess != null && hasProc)
                {
                    _onMuteProcess(_item.ProcessName);
                    muteBtn.Content = "Muted ✓";
                    muteBtn.IsEnabled = false;
                    muteBtn.Opacity = 0.5;
                }
            };
            killBtn.Click += (s, e) =>
            {
                if (_item.Pid > 0)
                    ProcessActionHelper.TryKillProcess(_item.Pid, _item.ProcessName, this);
            };
        }

        private void RefreshVerdictBanner()
        {
            string v = _item.Verdict ?? "SAFE";
            _verdictTitleText.Text = "SECURITY ASSESSMENT: " + _item.VerdictBadgeText;
            _verdictReasonText.Text = string.IsNullOrEmpty(_item.VerdictReason)
                ? "No suspicious indicators detected."
                : _item.VerdictReason;

            if (v == "THREAT")
            {
                _verdictBanner.Background = ProcessActionHelper.MakeFrozenBrush("#3A171C");
                _verdictBanner.BorderBrush = ProcessActionHelper.MakeFrozenBrush("#EF4444");
                _verdictTitleText.Foreground = ProcessActionHelper.MakeFrozenBrush("#F87171");
            }
            else if (v == "SUSPICIOUS")
            {
                _verdictBanner.Background = ProcessActionHelper.MakeFrozenBrush("#332512");
                _verdictBanner.BorderBrush = ProcessActionHelper.MakeFrozenBrush("#F59E0B");
                _verdictTitleText.Foreground = ProcessActionHelper.MakeFrozenBrush("#FBBF24");
            }
            else
            {
                _verdictBanner.Background = ProcessActionHelper.MakeFrozenBrush("#162E28");
                _verdictBanner.BorderBrush = ProcessActionHelper.MakeFrozenBrush("#10B981");
                _verdictTitleText.Foreground = ProcessActionHelper.MakeFrozenBrush("#34D399");
            }
        }

        private void CopyReportToClipboard()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Angel Core Logger - Event Report");
            sb.AppendLine("Verdict: " + _item.VerdictBadgeText + " (" + _item.VerdictReason + ")");
            sb.AppendLine("Time: " + _item.FullTime);
            sb.AppendLine("Badge: " + _item.Badge);
            sb.AppendLine("Title: " + _item.Title);
            sb.AppendLine("Explanation: " + _item.Subtitle);
            if (!string.IsNullOrEmpty(_item.Publisher))
                sb.AppendLine("Publisher: " + _item.TrustText);
            if (!string.IsNullOrEmpty(_item.ParentChain))
                sb.AppendLine("Process Tree: " + _item.ParentChain);
            if (!string.IsNullOrEmpty(_item.ProcessPath))
                sb.AppendLine("Executable: " + _item.ProcessPath);
            if (!string.IsNullOrEmpty(_item.EndpointDisplay))
                sb.AppendLine("Endpoint: " + _item.EndpointDisplay);
            if (!string.IsNullOrEmpty(_item.CommandLine))
                sb.AppendLine("Command Line: " + IpPrivacyHelper.ApplyIpMask(_item.CommandLine, _item.MaskIp));
            Clipboard.SetText(sb.ToString());
        }
    }
}
