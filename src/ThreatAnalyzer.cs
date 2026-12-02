using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace AngelSystemLoggerPro
{
    public static class ThreatAnalyzer
    {
        public static string NormalizeProcessKey(string processName)
        {
            if (string.IsNullOrWhiteSpace(processName)) return "";
            string clean = processName.Trim();
            if (clean.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                clean = clean.Substring(0, clean.Length - 4);
            return clean.ToLowerInvariant();
        }

        /// <summary>
        /// Evaluates an ActivityEventItem using both persistent user verdicts and real-time heuristics.
        /// Returns true if a Windows security notification should be triggered.
        /// </summary>
        public static bool EvaluateEvent(ActivityEventItem item, AppSettings settings)
        {
            if (item == null) return false;

            string key = NormalizeProcessKey(item.ProcessName);
            string savedVerdict = null;
            if (!string.IsNullOrEmpty(key) && settings != null && settings.ProcessVerdicts != null)
            {
                settings.ProcessVerdicts.TryGetValue(key, out savedVerdict);
            }

            if (!string.IsNullOrEmpty(savedVerdict))
            {
                string upper = savedVerdict.ToUpperInvariant();
                if (upper == "SAFE")
                {
                    ApplyVerdict(item, "TRUSTED", "Marked Safe (Clear) - remembered across launches; alerts suppressed.");
                    return false;
                }
                if (upper == "THREAT")
                {
                    ApplyVerdict(item, "THREAT", "Marked as a Threat by you - remembered across launches.");
                    return true;
                }
                if (upper == "SUSPICIOUS")
                {
                    ApplyVerdict(item, "SUSPICIOUS", "Marked Suspicious (Watch) by you - monitored across launches.");
                    return true;
                }
            }

            // Heuristic threat / suspicious activity analysis
            string cmd = (item.CommandLine ?? "").ToLowerInvariant();
            string path = (item.ProcessPath ?? "").ToLowerInvariant();
            string badge = (item.Badge ?? "").ToUpperInvariant();
            string title = (item.Title ?? "").ToLowerInvariant();

            bool hasEncodedScript = cmd.Contains("-enc ") || cmd.Contains("-encodedcommand") || cmd.Contains("[decoded base64:");
            bool isTempOrDownloads = path.Contains("\\appdata\\local\\temp\\") || path.Contains("\\downloads\\");
            bool isScriptHost = badge == "SILENT SCRIPT" || key == "mshta" || key == "wscript" || key == "cscript" || key == "bitsadmin";

            // High severity -> THREAT
            if (!item.IsSigned && hasEncodedScript)
            {
                ApplyVerdict(item, "THREAT", "Unsigned process executed an obfuscated / Base64-encoded command.");
                return true;
            }
            if (!item.IsSigned && isTempOrDownloads && (badge == "HIDDEN SPAWN" || badge == "BG NETWORK" || badge == "PORT OPENED"))
            {
                ApplyVerdict(item, "THREAT", "Unsigned executable running or communicating from Temp/Downloads.");
                return true;
            }

            // Medium severity -> SUSPICIOUS
            if (hasEncodedScript)
            {
                ApplyVerdict(item, "SUSPICIOUS", "PowerShell/script host executed a Base64-encoded command line.");
                return true;
            }
            if (badge == "FILE DROPPED" && !item.IsSigned)
            {
                ApplyVerdict(item, "SUSPICIOUS", "Unsigned executable or script file was written to Temp or Downloads.");
                return true;
            }
            if (badge == "STARTUP MOD")
            {
                ApplyVerdict(item, "SUSPICIOUS", "New program added itself to Windows Startup persistence registry.");
                return true;
            }
            if (badge == "SILENT SCRIPT" || (isScriptHost && item.Category == "HIDDEN"))
            {
                ApplyVerdict(item, "SUSPICIOUS", "Windowless script host launched silently in the background.");
                return true;
            }
            if (!item.IsSigned && (item.Category == "HIDDEN" || item.Category == "NETWORK" || badge == "PORT OPENED"))
            {
                ApplyVerdict(item, "SUSPICIOUS", "Unsigned / unverified binary performing background or network activity.");
                return true;
            }
            if (badge == "PORT OPENED" && !item.IsSigned)
            {
                ApplyVerdict(item, "SUSPICIOUS", "Unverified process opened a local listening port for incoming connections.");
                return true;
            }
            if ((badge == "MIC ACTIVE" || badge == "CAM ACTIVE") && !item.IsSigned)
            {
                ApplyVerdict(item, "SUSPICIOUS", "Unverified application accessed your Microphone or Webcam.");
                return true;
            }
            if (title.Contains("unverified") && item.Category == "HIDDEN")
            {
                ApplyVerdict(item, "SUSPICIOUS", "Unverified hidden background process detected.");
                return true;
            }

            // Default -> GOOD
            string goodReason = item.IsSigned && !string.IsNullOrEmpty(item.Publisher)
                ? string.Format("Signed & verified activity ({0}). No suspicious indicators detected.", item.Publisher)
                : "Normal local system telemetry. No suspicious indicators detected.";
            ApplyVerdict(item, "SAFE", goodReason);
            return false;
        }

        public static void ApplyVerdict(ActivityEventItem item, string verdict, string reason)
        {
            if (item == null) return;
            item.Verdict = verdict;
            item.VerdictReason = reason;

            if (verdict == "THREAT")
            {
                item.VerdictBg = ProcessActionHelper.MakeFrozenBrush("#451A1F");
                item.VerdictFg = ProcessActionHelper.MakeFrozenBrush("#F87171");
            }
            else if (verdict == "SUSPICIOUS")
            {
                item.VerdictBg = ProcessActionHelper.MakeFrozenBrush("#3A2A14");
                item.VerdictFg = ProcessActionHelper.MakeFrozenBrush("#FBBF24");
            }
            else
            {
                item.VerdictBg = ProcessActionHelper.MakeFrozenBrush("#162E28");
                item.VerdictFg = ProcessActionHelper.MakeFrozenBrush("#34D399");
            }
        }
    }
}
