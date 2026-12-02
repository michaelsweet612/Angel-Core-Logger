using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public class UpdateDialog : Window
    {
        private readonly UpdateInfo _info;
        private readonly string _exePath;
        private readonly Action _onRestartForUpdate;

        private Button _remindLaterBtn;
        private Button _updateNowBtn;
        private Button _openGitHubBtn;
        private StackPanel _progressPanel;
        private ProgressBar _progressBar;
        private TextBlock _progressText;
        private bool _isDownloading = false;

        public UpdateDialog(Window owner, UpdateInfo info, string exePath, Action onRestartForUpdate)
        {
            this.Owner = owner;
            _info = info;
            _exePath = exePath;
            _onRestartForUpdate = onRestartForUpdate;

            this.Title = "Update Available - Angel Core Logger";
            Rect wa = SystemParameters.WorkArea;
            this.Width = Math.Min(560, Math.Max(420, wa.Width - 40));
            this.Height = Math.Min(500, Math.Max(360, wa.Height - 40));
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
        CornerRadius='10' Background='#1A1A1E' BorderBrush='#D5A449' BorderThickness='1.4' ClipToBounds='True'>
    <Border.Resources>
        <Style x:Key='UpdDarkBtn' TargetType='Button'>
            <Setter Property='Background' Value='#26262D'/>
            <Setter Property='Foreground' Value='#E4E4E7'/>
            <Setter Property='BorderBrush' Value='#383844'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='14,7'/>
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
        <Style x:Key='UpdGoldBtn' TargetType='Button'>
            <Setter Property='Background' Value='#D5A449'/>
            <Setter Property='Foreground' Value='#161618'/>
            <Setter Property='FontWeight' Value='SemiBold'/>
            <Setter Property='FontSize' Value='12.5'/>
            <Setter Property='Cursor' Value='Hand'/>
            <Setter Property='Padding' Value='16,7'/>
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
            <RowDefinition Height='46'/>
            <RowDefinition Height='*'/>
            <RowDefinition Height='58'/>
        </Grid.RowDefinitions>

        <Border x:Name='UpdHeader' Grid.Row='0' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,0,0,1' Padding='16,0'>
            <Grid>
                <StackPanel Orientation='Horizontal' VerticalAlignment='Center'>
                    <Ellipse Width='8' Height='8' Fill='#34D399' Margin='0,0,8,0'/>
                    <TextBlock Text='New Version Available on GitHub' Foreground='#F4F4F5' FontSize='14' FontWeight='SemiBold' VerticalAlignment='Center'/>
                </StackPanel>
                <Button x:Name='UpdCloseX' Content='✕' Width='32' Height='28' HorizontalAlignment='Right' VerticalAlignment='Center'
                        Background='Transparent' Foreground='#A1A1AA' BorderThickness='0' Cursor='Hand' FontSize='13'/>
            </Grid>
        </Border>

        <Grid Grid.Row='1' Margin='18,14'>
            <Grid.RowDefinitions>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='Auto'/>
                <RowDefinition Height='*'/>
                <RowDefinition Height='Auto'/>
            </Grid.RowDefinitions>

            <Border Grid.Row='0' Background='#202026' BorderBrush='#2E2E36' BorderThickness='1' CornerRadius='8' Padding='14,11' Margin='0,0,0,12'>
                <Grid>
                    <StackPanel>
                        <TextBlock x:Name='ReleaseTitleText' Text='Angel Core Logger Update' Foreground='#F4F4F5' FontSize='14' FontWeight='SemiBold' TextWrapping='Wrap'/>
                        <TextBlock x:Name='VersionCompareText' Text='v3.0.2  →  v3.1.0' Foreground='#34D399' FontSize='12' FontFamily='Consolas' FontWeight='Bold' Margin='0,4,0,0'/>
                    </StackPanel>
                    <Button x:Name='OpenGitHubBtn' Style='{StaticResource UpdDarkBtn}' Content='View on GitHub' Padding='10,5' FontSize='11.5'
                            HorizontalAlignment='Right' VerticalAlignment='Center'/>
                </Grid>
            </Border>

            <TextBlock Grid.Row='1' Text=""WHAT'S NEW IN THIS RELEASE"" Foreground='#D5A449' FontSize='10.5' FontWeight='Bold' Margin='0,0,0,6'/>

            <Border Grid.Row='2' Background='#141418' BorderBrush='#2A2A33' BorderThickness='1' CornerRadius='8' Padding='12,10'>
                <ScrollViewer VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
                    <TextBox x:Name='ReleaseNotesBox' IsReadOnly='True' TextWrapping='Wrap' Background='Transparent'
                             Foreground='#E4E4E7' BorderThickness='0' FontSize='12' FontFamily='Segoe UI'/>
                </ScrollViewer>
            </Border>

            <StackPanel x:Name='ProgressPanel' Grid.Row='3' Visibility='Collapsed' Margin='0,12,0,0'>
                <TextBlock x:Name='ProgressText' Text='Downloading update...' Foreground='#D5A449' FontSize='11.5' FontFamily='Consolas' Margin='0,0,0,6'/>
                <ProgressBar x:Name='DownloadProgressBar' Height='8' Minimum='0' Maximum='100' Value='0' Background='#26262D' Foreground='#34D399' BorderThickness='0'/>
            </StackPanel>
        </Grid>

        <Border Grid.Row='2' Background='#222228' BorderBrush='#2E2E36' BorderThickness='0,1,0,0' Padding='18,0'>
            <StackPanel Orientation='Horizontal' HorizontalAlignment='Right' VerticalAlignment='Center'>
                <Button x:Name='RemindLaterBtn' Style='{StaticResource UpdDarkBtn}' Content='Remind Me Later' Margin='0,0,10,0'/>
                <Button x:Name='UpdateNowBtn' Style='{StaticResource UpdGoldBtn}' Content='Update Now'/>
            </StackPanel>
        </Border>
    </Grid>
</Border>";

            Border root = (Border)XamlReader.Parse(xaml);
            this.Content = root;

            Border hdr = (Border)root.FindName("UpdHeader");
            hdr.MouseLeftButtonDown += (s, e) => { try { this.DragMove(); } catch { } };

            Button closeX = (Button)root.FindName("UpdCloseX");
            closeX.Click += (s, e) => { if (!_isDownloading) this.Close(); };

            TextBlock titleText = (TextBlock)root.FindName("ReleaseTitleText");
            TextBlock versionText = (TextBlock)root.FindName("VersionCompareText");
            TextBox notesBox = (TextBox)root.FindName("ReleaseNotesBox");
            _openGitHubBtn = (Button)root.FindName("OpenGitHubBtn");
            _progressPanel = (StackPanel)root.FindName("ProgressPanel");
            _progressBar = (ProgressBar)root.FindName("DownloadProgressBar");
            _progressText = (TextBlock)root.FindName("ProgressText");
            _remindLaterBtn = (Button)root.FindName("RemindLaterBtn");
            _updateNowBtn = (Button)root.FindName("UpdateNowBtn");

            titleText.Text = _info.ReleaseTitle ?? ("Angel Core Logger " + _info.TagName);
            versionText.Inlines.Clear();
            versionText.Inlines.Add(new System.Windows.Documents.Run("Installed: ") { Foreground = ProcessActionHelper.MakeFrozenBrush("#A1A1AA") });
            versionText.Inlines.Add(new System.Windows.Documents.Run("v" + _info.CurrentVersion) { Foreground = ProcessActionHelper.MakeFrozenBrush("#F87171"), FontWeight = FontWeights.Bold });
            versionText.Inlines.Add(new System.Windows.Documents.Run("   →   ") { Foreground = ProcessActionHelper.MakeFrozenBrush("#71717A") });
            versionText.Inlines.Add(new System.Windows.Documents.Run("Latest: ") { Foreground = ProcessActionHelper.MakeFrozenBrush("#A1A1AA") });
            versionText.Inlines.Add(new System.Windows.Documents.Run("v" + _info.LatestVersion) { Foreground = ProcessActionHelper.MakeFrozenBrush("#34D399"), FontWeight = FontWeights.Bold });
            notesBox.Text = _info.ReleaseNotes ?? "Improvements and bug fixes.";

            _openGitHubBtn.Click += (s, e) =>
            {
                try
                {
                    if (!string.IsNullOrEmpty(_info.HtmlUrl))
                        Process.Start(new ProcessStartInfo { FileName = _info.HtmlUrl, UseShellExecute = true });
                }
                catch { }
            };

            _remindLaterBtn.Click += (s, e) =>
            {
                if (!_isDownloading) this.Close();
            };

            _updateNowBtn.Click += (s, e) => StartUpdateDownload();
        }

        private void StartUpdateDownload()
        {
            if (_isDownloading) return;
            _isDownloading = true;
            _updateNowBtn.IsEnabled = false;
            _remindLaterBtn.IsEnabled = false;
            _updateNowBtn.Opacity = 0.55;
            _remindLaterBtn.Opacity = 0.55;
            _progressPanel.Visibility = Visibility.Visible;
            _progressBar.Value = 5;
            _progressText.Text = "Connecting to GitHub Releases...";

            UpdateService.DownloadAndApplyUpdateAsync(_info, _exePath,
                (pct, msg) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _progressBar.Value = pct;
                        _progressText.Text = msg;
                    }));
                },
                (success, msg) =>
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (success)
                        {
                            _progressText.Text = msg;
                            this.Close();
                            if (_onRestartForUpdate != null) _onRestartForUpdate();
                        }
                        else
                        {
                            _isDownloading = false;
                            _updateNowBtn.IsEnabled = true;
                            _remindLaterBtn.IsEnabled = true;
                            _updateNowBtn.Opacity = 1.0;
                            _remindLaterBtn.Opacity = 1.0;
                            _progressText.Text = msg;
                            MessageBox.Show(this, msg, "Update Status", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }));
                });
        }
    }
}
