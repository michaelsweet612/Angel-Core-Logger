using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace AngelSystemLoggerPro
{
    public class UpdateInfo
    {
        public bool IsUpdateAvailable { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string TagName { get; set; }
        public string ReleaseTitle { get; set; }
        public string ReleaseNotes { get; set; }
        public string HtmlUrl { get; set; }
        public string ExeDownloadUrl { get; set; }
        public string ScriptDownloadUrl { get; set; }
        public string PublishedAt { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class UpdateService
    {
        public const string CurrentVersion = "3.7.0";
        public const string RepoOwner = "michaelsweet612";
        public const string RepoName = "Angel-Core-Logger";
        public static readonly string LatestReleaseApiUrl =
            string.Format("https://api.github.com/repos/{0}/{1}/releases/latest", RepoOwner, RepoName);

        public static void CheckForUpdatesAsync(Action<UpdateInfo> onCompleted)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                UpdateInfo result = CheckForUpdatesSync();
                if (onCompleted != null)
                {
                    onCompleted(result);
                }
            });
        }

        public static UpdateInfo CheckForUpdatesSync()
        {
            try
            {
                // Ensure TLS 1.2 is enabled on .NET Framework 4.x
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseApiUrl);
                req.Method = "GET";
                req.UserAgent = "AngelCoreLogger/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 10000;
                req.ReadWriteTimeout = 10000;

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    return ParseReleaseJson(json, CurrentVersion);
                }
            }
            catch (Exception ex)
            {
                return new UpdateInfo
                {
                    IsUpdateAvailable = false,
                    CurrentVersion = CurrentVersion,
                    ErrorMessage = ex.Message
                };
            }
        }

        public static UpdateInfo ParseReleaseJson(string json, string currentVersion)
        {
            UpdateInfo info = new UpdateInfo
            {
                CurrentVersion = currentVersion,
                IsUpdateAvailable = false
            };

            Dictionary<string, object> dict = JsonHelper.DeserializeDict(json);
            if (dict == null)
            {
                info.ErrorMessage = "Could not parse GitHub release response.";
                return info;
            }

            string tag = JsonHelper.GetStr(dict, "tag_name");
            string name = JsonHelper.GetStr(dict, "name");
            string body = JsonHelper.GetStr(dict, "body");
            string htmlUrl = JsonHelper.GetStr(dict, "html_url");
            string publishedAt = JsonHelper.GetStr(dict, "published_at");

            info.TagName = tag;
            info.LatestVersion = NormalizeVersionString(tag);
            info.ReleaseTitle = string.IsNullOrEmpty(name) ? ("Angel Core Logger " + tag) : name;
            info.ReleaseNotes = string.IsNullOrWhiteSpace(body) ? "Bug fixes and improvements." : body.Trim();
            info.HtmlUrl = string.IsNullOrEmpty(htmlUrl)
                ? string.Format("https://github.com/{0}/{1}/releases/latest", RepoOwner, RepoName)
                : htmlUrl;
            info.PublishedAt = publishedAt;

            foreach (object obj in JsonHelper.GetArray(dict, "assets"))
            {
                Dictionary<string, object> asset = obj as Dictionary<string, object>;
                if (asset == null) continue;
                string assetName = JsonHelper.GetStr(asset, "name");
                string dlUrl = JsonHelper.GetStr(asset, "browser_download_url");
                if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    info.ExeDownloadUrl = dlUrl;
                }
                else if (assetName.Equals("Start-LocalLogger.ps1", StringComparison.OrdinalIgnoreCase))
                {
                    info.ScriptDownloadUrl = dlUrl;
                }
            }

            info.IsUpdateAvailable = IsNewerVersion(info.LatestVersion, currentVersion);
            return info;
        }

        public static string NormalizeVersionString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "0.0.0";
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            return s.Trim();
        }

        public static bool IsNewerVersion(string candidate, string current)
        {
            Version vCand, vCurr;
            if (!TryParseSafeVersion(candidate, out vCand)) return false;
            if (!TryParseSafeVersion(current, out vCurr)) return false;
            return vCand > vCurr;
        }

        private static bool TryParseSafeVersion(string raw, out Version version)
        {
            string norm = NormalizeVersionString(raw);
            if (!norm.Contains(".")) norm += ".0";
            return Version.TryParse(norm, out version);
        }

        public static void DownloadAndApplyUpdateAsync(
            UpdateInfo info,
            string currentExePath,
            Action<int, string> onProgress,
            Action<bool, string> onComplete)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (info == null || string.IsNullOrEmpty(info.ExeDownloadUrl))
                    {
                        if (info != null && !string.IsNullOrEmpty(info.HtmlUrl))
                        {
                            Process.Start(new ProcessStartInfo { FileName = info.HtmlUrl, UseShellExecute = true });
                        }
                        if (onComplete != null)
                            onComplete(false, "Opened the GitHub release page in your browser.");
                        return;
                    }

                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                    string stagingDir = Path.Combine(AppSettings.GetAppDataDir(), "UpdateStaging");
                    Directory.CreateDirectory(stagingDir);

                    string stagedExe = Path.Combine(stagingDir, "AngelSystemLoggerPro.new.exe");
                    string stagedPs1 = Path.Combine(stagingDir, "Start-LocalLogger.new.ps1");

                    if (onProgress != null) onProgress(10, "Downloading AngelSystemLoggerPro.exe...");
                    DownloadFileWithProgress(info.ExeDownloadUrl, stagedExe, pct =>
                    {
                        if (onProgress != null)
                            onProgress(10 + (int)(pct * 0.75), string.Format("Downloading update... {0}%", pct));
                    });

                    bool hasStagedPs1 = false;
                    string exeDir = Path.GetDirectoryName(currentExePath) ?? AppDomain.CurrentDomain.BaseDirectory;
                    string targetPs1 = Path.Combine(exeDir, "Start-LocalLogger.ps1");
                    if (!string.IsNullOrEmpty(info.ScriptDownloadUrl) && File.Exists(targetPs1))
                    {
                        if (onProgress != null) onProgress(88, "Downloading Start-LocalLogger.ps1...");
                        DownloadFileWithProgress(info.ScriptDownloadUrl, stagedPs1, null);
                        hasStagedPs1 = File.Exists(stagedPs1);
                    }

                    if (onProgress != null) onProgress(95, "Preparing installer & restarting...");

                    int currentPid = Process.GetCurrentProcess().Id;
                    string updaterScript = Path.Combine(stagingDir, "apply-update.ps1");
                    StringBuilder ps = new StringBuilder();
                    ps.AppendLine("$ErrorActionPreference = 'SilentlyContinue'");
                    ps.AppendFormat("try {{ Wait-Process -Id {0} -Timeout 12 }} catch {{ }}\r\n", currentPid);
                    ps.AppendLine("Start-Sleep -Milliseconds 450");
                    ps.AppendFormat("Copy-Item -LiteralPath '{0}' -Destination '{1}' -Force\r\n",
                        stagedExe.Replace("'", "''"), currentExePath.Replace("'", "''"));
                    if (hasStagedPs1)
                    {
                        ps.AppendFormat("Copy-Item -LiteralPath '{0}' -Destination '{1}' -Force\r\n",
                            stagedPs1.Replace("'", "''"), targetPs1.Replace("'", "''"));
                    }
                    ps.AppendFormat("Start-Process -FilePath '{0}'\r\n", currentExePath.Replace("'", "''"));
                    File.WriteAllText(updaterScript, ps.ToString(), Encoding.UTF8);

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = string.Format("-NoLogo -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{0}\"", updaterScript),
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    Process.Start(psi);

                    if (onProgress != null) onProgress(100, "Restarting into new version...");
                    if (onComplete != null) onComplete(true, "Update staged. Restarting now...");
                }
                catch (Exception ex)
                {
                    if (onComplete != null) onComplete(false, "Update failed: " + ex.Message);
                }
            });
        }

        private static void DownloadFileWithProgress(string url, string destPath, Action<int> onPercent)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.UserAgent = "AngelCoreLogger/" + CurrentVersion;
            req.AllowAutoRedirect = true;
            req.Timeout = 30000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream input = resp.GetResponseStream())
            using (FileStream output = new FileStream(destPath, FileMode.Create, FileAccess.Write))
            {
                long total = resp.ContentLength;
                byte[] buffer = new byte[16384];
                long downloaded = 0;
                int read;
                int lastPct = -1;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    downloaded += read;
                    if (onPercent != null && total > 0)
                    {
                        int pct = (int)Math.Min(100, (downloaded * 100L) / total);
                        if (pct != lastPct)
                        {
                            lastPct = pct;
                            onPercent(pct);
                        }
                    }
                }
            }
        }
    }
}
