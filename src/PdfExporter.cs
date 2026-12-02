using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AngelSystemLoggerPro
{
    /// <summary>
    /// Zero-dependency native PDF 1.4 writer that exports single events or full system
    /// snapshots using Angel Core Logger's exact dark-theme color palette and card layout.
    /// </summary>
    public static class PdfExporter
    {
        private const double PageW = 612.0; // US Letter width in points
        private const double PageH = 792.0; // US Letter height in points
        private const double MarginX = 34.0;
        private const double TopY = 758.0;
        private const double BottomY = 44.0;
        private const double ContentW = PageW - (MarginX * 2.0);

        private sealed class PdfDocBuilder
        {
            private readonly List<StringBuilder> _pages = new List<StringBuilder>();
            private StringBuilder _cur;
            private double _cursorY;
            private readonly string _runningHeader;

            public double CursorY { get { return _cursorY; } set { _cursorY = value; } }

            public PdfDocBuilder(string runningHeader)
            {
                _runningHeader = runningHeader;
                NewPage(false);
            }

            public void NewPage(bool drawContinuationHeader)
            {
                _cur = new StringBuilder();
                _pages.Add(_cur);

                // Full-page dark background (#18181B) matching Angel Core Logger
                FillRect(0, 0, PageW, PageH, "#18181B");

                if (drawContinuationHeader)
                {
                    FillRect(0, PageH - 30, PageW, 30, "#1F1F24");
                    FillRect(0, PageH - 31, PageW, 1, "#2A2A32");
                    DrawText(MarginX, PageH - 19, _runningHeader, "F2", 8.5, "#D5A449");
                    DrawTextRight(PageW - MarginX, PageH - 19, "ANGEL CORE LOGGER", "F1", 8.0, "#71717A");
                    _cursorY = PageH - 46;
                }
                else
                {
                    _cursorY = TopY;
                }
            }

            public void EnsureSpace(double neededHeight)
            {
                if (_cursorY - neededHeight < BottomY)
                {
                    NewPage(true);
                }
            }

            public void FillRect(double x, double y, double w, double h, string hex)
            {
                double r, g, b;
                HexToRgb(hex, out r, out g, out b);
                _cur.AppendFormat(CultureInfo.InvariantCulture,
                    "{0:0.###} {1:0.###} {2:0.###} rg {3:0.##} {4:0.##} {5:0.##} {6:0.##} re f\n",
                    r, g, b, x, y, w, h);
            }

            public void FillAndStrokeRect(double x, double y, double w, double h, string fillHex, string strokeHex, double lineWidth)
            {
                double fr, fg, fb, sr, sg, sb;
                HexToRgb(fillHex, out fr, out fg, out fb);
                HexToRgb(strokeHex, out sr, out sg, out sb);
                _cur.AppendFormat(CultureInfo.InvariantCulture,
                    "{0:0.###} {1:0.###} {2:0.###} rg {3:0.###} {4:0.###} {5:0.###} RG {6:0.##} w {7:0.##} {8:0.##} {9:0.##} {10:0.##} re B\n",
                    fr, fg, fb, sr, sg, sb, lineWidth, x, y, w, h);
            }

            public void DrawText(double x, double y, string text, string fontName, double fontSize, string hex)
            {
                if (string.IsNullOrEmpty(text)) return;
                double r, g, b;
                HexToRgb(hex, out r, out g, out b);
                string escaped = EscapePdfString(SanitizeText(text));
                _cur.AppendFormat(CultureInfo.InvariantCulture,
                    "BT /{0} {1:0.##} Tf {2:0.###} {3:0.###} {4:0.###} rg {5:0.##} {6:0.##} Td ({7}) Tj ET\n",
                    fontName, fontSize, r, g, b, x, y, escaped);
            }

            public void DrawTextRight(double rightX, double y, string text, string fontName, double fontSize, string hex)
            {
                if (string.IsNullOrEmpty(text)) return;
                string clean = SanitizeText(text);
                double approxW = EstimateWidth(clean, fontName, fontSize);
                DrawText(Math.Max(MarginX, rightX - approxW), y, clean, fontName, fontSize, hex);
            }

            public void SaveToFile(string filePath)
            {
                // Add page footers with total page count
                int totalPages = _pages.Count;
                for (int i = 0; i < totalPages; i++)
                {
                    _cur = _pages[i];
                    FillRect(0, 0, PageW, 28, "#1F1F24");
                    FillRect(0, 28, PageW, 1, "#2A2A32");
                    DrawText(MarginX, 11, "Angel Core Logger - 100% Local Privacy Telemetry", "F1", 7.5, "#71717A");
                    DrawTextRight(PageW - MarginX, 11, string.Format("Page {0} of {1}", i + 1, totalPages), "F1", 7.5, "#A1A1AA");
                }

                // Build valid PDF 1.4 binary with exact byte offsets in xref table
                // Object numbering:
                // 1: Catalog
                // 2: Pages
                // 3: Font F1 (Helvetica)
                // 4: Font F2 (Helvetica-Bold)
                // 5: Font F3 (Courier)
                // For each page i (0..N-1):
                //   pageObjId    = 6 + i*2
                //   contentObjId = 7 + i*2
                List<byte[]> objects = new List<byte[]>();

                StringBuilder kidsRef = new StringBuilder();
                for (int i = 0; i < totalPages; i++)
                {
                    if (i > 0) kidsRef.Append(' ');
                    kidsRef.AppendFormat("{0} 0 R", 6 + i * 2);
                }

                objects.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
                objects.Add(Encoding.ASCII.GetBytes(string.Format("<< /Type /Pages /Kids [ {0} ] /Count {1} >>", kidsRef, totalPages)));
                objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
                objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));
                objects.Add(Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Courier /Encoding /WinAnsiEncoding >>"));

                for (int i = 0; i < totalPages; i++)
                {
                    int contentId = 7 + i * 2;
                    string pageDict = string.Format(CultureInfo.InvariantCulture,
                        "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {0:0.##} {1:0.##}] /Resources << /Font << /F1 3 0 R /F2 4 0 R /F3 5 0 R >> >> /Contents {2} 0 R >>",
                        PageW, PageH, contentId);
                    objects.Add(Encoding.ASCII.GetBytes(pageDict));

                    byte[] streamBytes = Encoding.ASCII.GetBytes(_pages[i].ToString());
                    using (MemoryStream cms = new MemoryStream())
                    {
                        byte[] header = Encoding.ASCII.GetBytes(string.Format("<< /Length {0} >>\nstream\n", streamBytes.Length));
                        byte[] footer = Encoding.ASCII.GetBytes("\nendstream");
                        cms.Write(header, 0, header.Length);
                        cms.Write(streamBytes, 0, streamBytes.Length);
                        cms.Write(footer, 0, footer.Length);
                        objects.Add(cms.ToArray());
                    }
                }

                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                {
                    WriteAscii(fs, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
                    List<long> offsets = new List<long>();
                    offsets.Add(0); // object 0

                    for (int idx = 0; idx < objects.Count; idx++)
                    {
                        offsets.Add(fs.Position);
                        WriteAscii(fs, string.Format("{0} 0 obj\n", idx + 1));
                        fs.Write(objects[idx], 0, objects[idx].Length);
                        WriteAscii(fs, "\nendobj\n");
                    }

                    long xrefPos = fs.Position;
                    WriteAscii(fs, string.Format("xref\n0 {0}\n", offsets.Count));
                    WriteAscii(fs, "0000000000 65535 f \n");
                    for (int i = 1; i < offsets.Count; i++)
                    {
                        WriteAscii(fs, string.Format(CultureInfo.InvariantCulture, "{0:0000000000} 00000 n \n", offsets[i]));
                    }

                    WriteAscii(fs, string.Format(
                        "trailer\n<< /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF\n",
                        offsets.Count, xrefPos));
                }
            }

            private static void WriteAscii(Stream s, string text)
            {
                byte[] b = Encoding.ASCII.GetBytes(text);
                s.Write(b, 0, b.Length);
            }
        }

        public static void ExportSingleEvent(string filePath, ActivityEventItem ev, string appVersion)
        {
            if (ev == null) throw new ArgumentNullException("ev");

            PdfDocBuilder doc = new PdfDocBuilder("EVENT X-RAY REPORT  |  " + (ev.Badge ?? "EVENT"));

            // Header Banner
            DrawHeaderBanner(doc, "ANGEL CORE LOGGER", "Event Inspector X-Ray Report", appVersion, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            string bgHex, fgHex, dotHex;
            GetCategoryHexColors(ev.Category, ev.Severity, out bgHex, out fgHex, out dotHex);

            // Top summary card
            List<string> titleLines = WrapText(ev.Title ?? "", "F2", 12.0, ContentW - 28);
            List<string> subLines = WrapText(ev.Subtitle ?? "", "F1", 9.5, ContentW - 28);
            double heroH = 44 + (titleLines.Count * 15.5) + (subLines.Count * 13.0) + 12;
            doc.EnsureSpace(heroH);
            double cardBottom = doc.CursorY - heroH;
            doc.FillAndStrokeRect(MarginX, cardBottom, ContentW, heroH, "#202025", "#383844", 1.0);

            // Badge pill
            string badgeText = string.IsNullOrEmpty(ev.Badge) ? "EVENT" : ev.Badge;
            double badgeW = Math.Max(72, EstimateWidth(badgeText, "F2", 8.5) + 22);
            double badgeY = doc.CursorY - 26;
            doc.FillRect(MarginX + 14, badgeY, badgeW, 16, bgHex);
            doc.FillRect(MarginX + 20, badgeY + 5.5, 5, 5, dotHex);
            doc.DrawText(MarginX + 29, badgeY + 4.5, badgeText, "F2", 8.5, fgHex);

            // Timestamp right
            doc.DrawTextRight(MarginX + ContentW - 14, badgeY + 4.5, ev.FullTime ?? ev.Time ?? "", "F3", 8.5, "#A1A1AA");

            // Trust line
            string trustStr = string.IsNullOrEmpty(ev.TrustText) ? "System Telemetry Event" : ev.TrustText;
            string trustColor = ev.IsSigned ? "#34D399" : "#F87171";
            double y = badgeY - 15;
            doc.DrawText(MarginX + 14, y, trustStr, "F2", 9.0, trustColor);
            y -= 17;

            foreach (string line in titleLines)
            {
                doc.DrawText(MarginX + 14, y, line, "F2", 12.0, "#F4F4F5");
                y -= 15.5;
            }
            y -= 2;
            foreach (string line in subLines)
            {
                doc.DrawText(MarginX + 14, y, line, "F1", 9.5, "#A1A1AA");
                y -= 13.0;
            }

            doc.CursorY = cardBottom - 14;

            // Detail blocks matching the Event Inspector layout
            string parentVal = string.IsNullOrEmpty(ev.ParentChain) ? (ev.Pid > 0 ? ("PID " + ev.Pid) : "N/A") : ev.ParentChain;
            string pathVal = string.IsNullOrEmpty(ev.ProcessPath) ? "Protected / Not Applicable" : ev.ProcessPath;
            string endpointVal = string.IsNullOrEmpty(ev.EndpointDisplay) ? "No external network endpoint" : ev.EndpointDisplay;
            string cmdVal = string.IsNullOrEmpty(ev.CommandLine) ? (ev.Details ?? "—") : ev.CommandLine;

            DrawInspectorField(doc, "PARENT & PROCESS CHAIN", parentVal, "#D4D4D8");
            DrawInspectorField(doc, "EXECUTABLE / FILE PATH", pathVal, "#D4D4D8");
            DrawInspectorField(doc, "NETWORK ENDPOINT / HOST", endpointVal, "#34D399");
            DrawInspectorField(doc, "COMMAND LINE / DECODED SCRIPT", cmdVal, "#E4E4E7");

            if (!string.IsNullOrEmpty(ev.Details) && ev.Details != cmdVal)
            {
                DrawInspectorField(doc, "ADDITIONAL DETAILS", ev.Details, "#A1A1AA");
            }

            doc.SaveToFile(filePath);
        }

        public static void ExportFullSnapshot(
            string filePath,
            string appVersion,
            int cntAll,
            int cntHidden,
            int cntNetDns,
            int cntAppWin,
            int cntPrivSys,
            int totalHiddenProcs,
            IList<ActivityEventItem> events,
            IList<NetworkConnectionItem> connections,
            IList<PrivacyAccessItem> privacyItems,
            bool maskIp)
        {
            PdfDocBuilder doc = new PdfDocBuilder("FULL SYSTEM SNAPSHOT  |  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            DrawHeaderBanner(doc, "ANGEL CORE LOGGER", "Full Local System Snapshot & Activity Report", appVersion,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + (maskIp ? "  |  IPs Masked" : "  |  IPs Visible"));

            // 5 KPI Stat Cards matching the main UI
            double gap = 8.0;
            double kpiW = (ContentW - (gap * 4)) / 5.0;
            double kpiH = 44.0;
            doc.EnsureSpace(kpiH + 14);
            double kpiBottom = doc.CursorY - kpiH;

            DrawKpiCard(doc, MarginX + (kpiW + gap) * 0, kpiBottom, kpiW, kpiH, "ALL EVENTS", cntAll.ToString(), "#D5A449", "#A1A1AA", "#F4F4F5");
            DrawKpiCard(doc, MarginX + (kpiW + gap) * 1, kpiBottom, kpiW, kpiH, "HIDDEN BG", cntHidden.ToString(), "#382E1E", "#D5A449", "#FBBF24");
            DrawKpiCard(doc, MarginX + (kpiW + gap) * 2, kpiBottom, kpiW, kpiH, "NETWORK & DNS", cntNetDns.ToString(), "#1E3A34", "#34D399", "#34D399");
            DrawKpiCard(doc, MarginX + (kpiW + gap) * 3, kpiBottom, kpiW, kpiH, "APPS & TABS", cntAppWin.ToString(), "#23354D", "#60A5FA", "#60A5FA");
            DrawKpiCard(doc, MarginX + (kpiW + gap) * 4, kpiBottom, kpiW, kpiH, "PRIVACY & SYS", cntPrivSys.ToString(), "#3D262A", "#F87171", "#F87171");

            doc.CursorY = kpiBottom - 16;

            // Activity Feed Section
            DrawSectionHeader(doc, string.Format("LIVE ACTIVITY STREAM ({0} EVENTS)", events != null ? events.Count : 0));

            if (events == null || events.Count == 0)
            {
                DrawEmptyBanner(doc, "No activity events recorded in this session.");
            }
            else
            {
                int limit = Math.Min(events.Count, 250);
                for (int i = 0; i < limit; i++)
                {
                    DrawEventCard(doc, events[i]);
                }
            }

            // Network Connections Section
            doc.CursorY -= 6;
            DrawSectionHeader(doc, string.Format("EXTERNAL NETWORK CONNECTIONS ({0})", connections != null ? connections.Count : 0));
            if (connections == null || connections.Count == 0)
            {
                DrawEmptyBanner(doc, "No external network connections captured.");
            }
            else
            {
                int limit = Math.Min(connections.Count, 80);
                for (int i = 0; i < limit; i++)
                {
                    NetworkConnectionItem nc = connections[i];
                    List<string> epLines = WrapText(nc.EndpointLine ?? "", "F3", 8.0, ContentW - 110);
                    double h = 34 + (epLines.Count * 11.0);
                    doc.EnsureSpace(h + 6);
                    double b = doc.CursorY - h;
                    doc.FillAndStrokeRect(MarginX, b, ContentW, h, "#202025", "#2A2A33", 0.8);

                    string tagBg = nc.IsHidden ? "#332818" : "#1B2A3E";
                    string tagFg = nc.IsHidden ? "#FBBF24" : "#60A5FA";
                    doc.FillRect(MarginX + 10, doc.CursorY - 21, 76, 14, tagBg);
                    doc.DrawText(MarginX + 15, doc.CursorY - 17, nc.VisibilityTag, "F2", 7.5, tagFg);

                    doc.DrawText(MarginX + 96, doc.CursorY - 15, nc.DisplayProcess ?? "", "F2", 9.5, "#F4F4F5");
                    double ey = doc.CursorY - 27;
                    foreach (string el in epLines)
                    {
                        doc.DrawText(MarginX + 96, ey, el, "F3", 8.0, "#34D399");
                        ey -= 11.0;
                    }
                    doc.DrawText(MarginX + 96, b + 6, nc.TrustMeta ?? "", "F1", 7.5, "#A1A1AA");
                    doc.CursorY = b - 6;
                }
            }

            // Hardware Privacy Section
            doc.CursorY -= 6;
            DrawSectionHeader(doc, string.Format("HARDWARE PRIVACY ACCESS - MIC / WEBCAM / LOCATION ({0})", privacyItems != null ? privacyItems.Count : 0));
            if (privacyItems == null || privacyItems.Count == 0)
            {
                DrawEmptyBanner(doc, "No hardware privacy access entries recorded.");
            }
            else
            {
                int limit = Math.Min(privacyItems.Count, 50);
                for (int i = 0; i < limit; i++)
                {
                    PrivacyAccessItem pi = privacyItems[i];
                    List<string> detLines = WrapText(pi.DetailsLine ?? "", "F1", 8.0, ContentW - 120);
                    double h = 24 + (detLines.Count * 11.0);
                    doc.EnsureSpace(h + 6);
                    double b = doc.CursorY - h;
                    doc.FillAndStrokeRect(MarginX, b, ContentW, h, "#202025", "#2A2A33", 0.8);

                    string bg = pi.IsActive ? "#3D1C22" : "#1B2A3E";
                    string fg = pi.IsActive ? "#F87171" : "#60A5FA";
                    doc.FillRect(MarginX + 10, doc.CursorY - 21, 86, 14, bg);
                    doc.DrawText(MarginX + 15, doc.CursorY - 17, pi.StatusBadge ?? "", "F2", 7.5, fg);

                    doc.DrawText(MarginX + 106, doc.CursorY - 15, pi.AppName ?? "", "F2", 9.5, "#F4F4F5");
                    double py = doc.CursorY - 27;
                    foreach (string dl in detLines)
                    {
                        doc.DrawText(MarginX + 106, py, dl, "F1", 8.0, "#A1A1AA");
                        py -= 11.0;
                    }
                    doc.CursorY = b - 6;
                }
            }

            doc.SaveToFile(filePath);
        }

        private static void DrawHeaderBanner(PdfDocBuilder doc, string appName, string subtitle, string version, string timestamp)
        {
            double bannerH = 58.0;
            double bottom = PageH - bannerH;
            doc.FillRect(0, bottom, PageW, bannerH, "#1F1F24");
            doc.FillRect(0, bottom, PageW, 2.0, "#D5A449");

            // Status dot + title
            doc.FillRect(MarginX, PageH - 25, 7, 7, "#34D399");
            doc.DrawText(MarginX + 13, PageH - 25, appName, "F2", 14.0, "#F4F4F5");

            // Version pill
            string verLabel = "v" + (version ?? "3.1.0").TrimStart('v');
            double vw = EstimateWidth(verLabel, "F2", 8.0) + 12;
            double vx = MarginX + 13 + EstimateWidth(appName, "F2", 14.0) + 10;
            doc.FillAndStrokeRect(vx, PageH - 26, vw, 13, "#272730", "#383844", 0.8);
            doc.DrawText(vx + 6, PageH - 22.5, verLabel, "F2", 8.0, "#D5A449");

            doc.DrawText(MarginX, PageH - 44, subtitle, "F1", 9.5, "#A1A1AA");
            doc.DrawTextRight(PageW - MarginX, PageH - 44, timestamp, "F3", 8.5, "#71717A");

            doc.CursorY = bottom - 16;
        }

        private static void DrawKpiCard(PdfDocBuilder doc, double x, double y, double w, double h,
            string label, string value, string borderHex, string labelHex, string valueHex)
        {
            doc.FillAndStrokeRect(x, y, w, h, "#222227", borderHex, 1.0);
            doc.DrawText(x + 9, y + h - 14, label, "F2", 7.2, labelHex);
            doc.DrawText(x + 9, y + 10, value, "F2", 14.0, valueHex);
        }

        private static void DrawSectionHeader(PdfDocBuilder doc, string title)
        {
            doc.EnsureSpace(24);
            doc.DrawText(MarginX, doc.CursorY - 10, title, "F2", 9.0, "#D5A449");
            doc.FillRect(MarginX, doc.CursorY - 15, ContentW, 0.8, "#2E2E36");
            doc.CursorY -= 23;
        }

        private static void DrawEmptyBanner(PdfDocBuilder doc, string msg)
        {
            doc.EnsureSpace(28);
            double b = doc.CursorY - 24;
            doc.FillAndStrokeRect(MarginX, b, ContentW, 24, "#202025", "#2A2A33", 0.8);
            doc.DrawText(MarginX + 12, b + 8, msg, "F1", 8.5, "#71717A");
            doc.CursorY = b - 10;
        }

        private static void DrawInspectorField(PdfDocBuilder doc, string label, string value, string valueColor)
        {
            List<string> lines = WrapText(value ?? "—", "F3", 8.5, ContentW - 22);
            double boxH = Math.Max(24.0, (lines.Count * 11.5) + 14.0);
            double totalH = 14.0 + boxH;
            doc.EnsureSpace(totalH + 10);

            doc.DrawText(MarginX, doc.CursorY - 9, label, "F2", 8.0, "#D5A449");
            double boxTop = doc.CursorY - 14.0;
            double boxBottom = boxTop - boxH;
            doc.FillAndStrokeRect(MarginX, boxBottom, ContentW, boxH, "#141418", "#282830", 0.9);

            double ty = boxTop - 13.0;
            foreach (string line in lines)
            {
                doc.DrawText(MarginX + 10, ty, line, "F3", 8.5, valueColor);
                ty -= 11.5;
            }

            doc.CursorY = boxBottom - 10;
        }

        private static void DrawEventCard(PdfDocBuilder doc, ActivityEventItem ev)
        {
            string bgHex, fgHex, dotHex;
            GetCategoryHexColors(ev.Category, ev.Severity, out bgHex, out fgHex, out dotHex);

            double leftColW = 104.0;
            double textW = ContentW - leftColW - 62.0;

            List<string> titleLines = WrapText(ev.Title ?? "", "F2", 9.2, textW);
            List<string> subLines = WrapText(ev.Subtitle ?? "", "F1", 8.2, textW);
            List<string> detLines = WrapText(ev.Details ?? "", "F3", 7.4, textW);
            if (detLines.Count > 3) detLines = detLines.GetRange(0, 3);

            double rightTextH = (titleLines.Count * 11.8) + (subLines.Count * 10.5) + (detLines.Count * 9.5) + 16.0;
            double cardH = Math.Max(42.0, rightTextH);

            doc.EnsureSpace(cardH + 6);
            double cardBottom = doc.CursorY - cardH;
            doc.FillAndStrokeRect(MarginX, cardBottom, ContentW, cardH, "#202025", "#2A2A33", 0.8);

            // Badge pill in left column
            string badge = string.IsNullOrEmpty(ev.Badge) ? "EVENT" : ev.Badge;
            double pillW = Math.Min(leftColW - 10, Math.Max(58, EstimateWidth(badge, "F2", 7.2) + 18));
            double pillY = doc.CursorY - 21;
            doc.FillRect(MarginX + 10, pillY, pillW, 14, bgHex);
            doc.FillRect(MarginX + 15, pillY + 5, 4, 4, dotHex);
            doc.DrawText(MarginX + 22, pillY + 4, badge, "F2", 7.2, fgHex);

            // Trust text below badge
            if (!string.IsNullOrEmpty(ev.TrustText))
            {
                string shortTrust = ev.TrustText.Length > 20 ? ev.TrustText.Substring(0, 19) + "..." : ev.TrustText;
                doc.DrawText(MarginX + 10, pillY - 11, shortTrust, "F1", 7.0, ev.IsSigned ? "#34D399" : "#F87171");
            }

            // Middle content
            double tx = MarginX + leftColW + 6;
            double ty = doc.CursorY - 14;
            foreach (string tl in titleLines)
            {
                doc.DrawText(tx, ty, tl, "F2", 9.2, "#F4F4F5");
                ty -= 11.8;
            }
            foreach (string sl in subLines)
            {
                doc.DrawText(tx, ty, sl, "F1", 8.2, "#A1A1AA");
                ty -= 10.5;
            }
            foreach (string dl in detLines)
            {
                doc.DrawText(tx, ty, dl, "F3", 7.4, "#71717A");
                ty -= 9.5;
            }

            // Timestamp on right
            doc.DrawTextRight(MarginX + ContentW - 10, doc.CursorY - 14, ev.Time ?? "", "F3", 8.0, "#71717A");

            doc.CursorY = cardBottom - 6;
        }

        private static void GetCategoryHexColors(string category, string severity, out string bgHex, out string fgHex, out string dotHex)
        {
            bgHex = "#27272E"; fgHex = "#E4E4E7"; dotHex = "#A1A1AA";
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
        }

        private static void HexToRgb(string hex, out double r, out double g, out double b)
        {
            string c = (hex ?? "#000000").TrimStart('#');
            if (c.Length == 8) c = c.Substring(2); // drop alpha if ARGB
            if (c.Length != 6) { r = g = b = 0; return; }
            r = int.Parse(c.Substring(0, 2), NumberStyles.HexNumber) / 255.0;
            g = int.Parse(c.Substring(2, 2), NumberStyles.HexNumber) / 255.0;
            b = int.Parse(c.Substring(4, 2), NumberStyles.HexNumber) / 255.0;
        }

        private static string SanitizeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\r' || ch == '\n' || ch == '\t') { sb.Append(' '); continue; }
                if (ch == '\u2713' || ch == '\u2714') { sb.Append("[OK]"); continue; }
                if (ch == '\u26A0') { sb.Append("[!]"); continue; }
                if (ch == '\u2022' || ch == '\u25CF') { sb.Append('-'); continue; }
                if (ch == '\u2014' || ch == '\u2013') { sb.Append('-'); continue; }
                if (ch == '\u2192') { sb.Append("->"); continue; }
                if (ch == '\u2018' || ch == '\u2019') { sb.Append('\''); continue; }
                if (ch == '\u201C' || ch == '\u201D') { sb.Append('"'); continue; }
                if (ch >= 32 && ch <= 126) sb.Append(ch);
                else sb.Append('?');
            }
            return sb.ToString();
        }

        private static string EscapePdfString(string text)
        {
            return text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static double EstimateWidth(string text, string fontName, double fontSize)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            double factor = (fontName == "F3") ? 0.60 : (fontName == "F2" ? 0.55 : 0.52);
            return text.Length * fontSize * factor;
        }

        private static List<string> WrapText(string text, string fontName, double fontSize, double maxWidth)
        {
            List<string> lines = new List<string>();
            string clean = SanitizeText(text).Trim();
            if (string.IsNullOrEmpty(clean)) return lines;

            double charW = fontSize * ((fontName == "F3") ? 0.60 : (fontName == "F2" ? 0.55 : 0.52));
            int maxChars = Math.Max(12, (int)Math.Floor(maxWidth / Math.Max(1.0, charW)));

            string[] words = clean.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder cur = new StringBuilder();
            foreach (string word in words)
            {
                if (word.Length > maxChars)
                {
                    if (cur.Length > 0) { lines.Add(cur.ToString()); cur.Length = 0; }
                    int pos = 0;
                    while (pos < word.Length)
                    {
                        int len = Math.Min(maxChars, word.Length - pos);
                        lines.Add(word.Substring(pos, len));
                        pos += len;
                    }
                    continue;
                }

                if (cur.Length == 0)
                {
                    cur.Append(word);
                }
                else if (cur.Length + 1 + word.Length <= maxChars)
                {
                    cur.Append(' ').Append(word);
                }
                else
                {
                    lines.Add(cur.ToString());
                    cur.Length = 0;
                    cur.Append(word);
                }
            }
            if (cur.Length > 0) lines.Add(cur.ToString());
            return lines;
        }
    }
}
