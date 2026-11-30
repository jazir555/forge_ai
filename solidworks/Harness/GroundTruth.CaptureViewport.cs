using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SolidWorks.Interop.sldworks;

namespace Forge.SolidWorks
{
    /// <summary>
    /// INDEPENDENT ground truth for capture_viewport (tool 234). Deliberately does NOT trust the handler's own
    /// FilePath/PngWidth/PngHeight — re-derives the expected output path from the SAME intent text via its OWN
    /// view-name allowlist (never the handler's path helper or result object, same shape as
    /// GroundTruth.SaveDocumentAs), then independently re-reads and re-decodes the file's own BMP header itself
    /// (2026-08-01: switched from PNG/SaveAs to BMP/SaveBMP — see the GOTCHA in CaptureViewport.cs). Read-only.
    /// </summary>
    public static partial class GroundTruth
    {
        public static JObject MeasureCaptureViewport(IModelDoc2 model, string intent)
        {
            var mo = new JObject();
            string expected = Path.Combine(Path.GetTempPath(), "forge-capture-" + GtCaptureViewName(intent) + ".bmp");
            mo["expectedPath"] = expected;

            bool exists = File.Exists(expected);
            mo["exists"] = exists;
            if (!exists) return mo;

            long len = 0; try { len = new FileInfo(expected).Length; } catch { }
            mo["bytes"] = len;

            int w = -1, h = -1;
            try
            {
                using (var fs = File.OpenRead(expected))
                {
                    byte[] header = new byte[26];
                    int read = fs.Read(header, 0, 26);
                    if (read == 26 && header[0] == (byte)'B' && header[1] == (byte)'M')
                    {
                        w = header[18] | (header[19] << 8) | (header[20] << 16) | (header[21] << 24);
                        h = System.Math.Abs(header[22] | (header[23] << 8) | (header[24] << 16) | (header[25] << 24));
                    }
                }
            }
            catch { }
            mo["width"] = w;
            mo["height"] = h;
            return mo;
        }

        private static string GtCaptureViewName(string intent)
        {
            string c = (intent ?? "").ToLowerInvariant();
            if (Regex.IsMatch(c, @"\bfront\b")) return "front";
            if (Regex.IsMatch(c, @"\bback\b|\brear\b")) return "back";
            if (Regex.IsMatch(c, @"\bleft\b")) return "left";
            if (Regex.IsMatch(c, @"\bright\b")) return "right";
            if (Regex.IsMatch(c, @"\btop\b")) return "top";
            if (Regex.IsMatch(c, @"\bbottom\b")) return "bottom";
            return "isometric";
        }
    }
}
