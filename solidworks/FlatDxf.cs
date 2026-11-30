using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace Forge.SolidWorks
{
    public class FlatDxfResult
    {
        public int SheetMetalParts;   // parts that ARE sheet metal (a flat pattern can be produced)
        public int Exported;          // DXFs written AND verified on disk
        public int Skipped;           // parts skipped: not sheet metal
        public int Failed;            // sheet-metal parts we tried but couldn't export
        public string OutputDir;
        public List<string> Files = new List<string>();
        public string Info;
        public string Error;
        public List<string> Diag = new List<string>();
    }

    /// <summary>
    /// Demo #10 "Laser-ready in one line" — export every sheet-metal part in the open assembly (or the open
    /// part) as a laser-ready flat-pattern DXF into a folder. WRITES DXF files only; NEVER
    /// modifies or saves the source models. Non-sheet-metal parts are skipped cleanly (Rule #4 partial success),
    /// each export is per-item try/catch, and every DXF is VERIFIED on disk before it's counted (Rule #6 — the
    /// ExportToDWG2 return code alone is not trusted). Idempotent: a rerun overwrites the same files (Rule #5).
    /// Verified INDEPENDENTLY by GroundTruth.MeasureFlatDxf (own sheet-metal scan + on-disk DXF count).
    /// </summary>
    public static class FlatDxf
    {
        public static bool IsFlatDxfIntent(string cmd)
        {
            if (string.IsNullOrEmpty(cmd)) return false;
            cmd = cmd.ToLowerInvariant();
            bool dxf = Regex.IsMatch(cmd, @"\b(dxf|dwg|flat[- ]?pattern|laser|laser[- ]?ready|nest)\b");
            bool exp = Regex.IsMatch(cmd, @"\b(export|save|write|flatten|output|generate)\b") || cmd.Contains("flat pattern");
            return dxf && (exp || cmd.Contains("flat"));
        }

        // The output folder is a fixed convention off the model's own directory, so GroundTruth can re-derive it
        // independently without any shared code. Unsaved doc → a temp folder.
        public static string OutputDirFor(IModelDoc2 model)
        {
            string p = null; try { p = model.GetPathName(); } catch { }
            string baseDir = !string.IsNullOrEmpty(p)
                ? Path.GetDirectoryName(p)
                : Path.Combine(Path.GetTempPath(), "forge-flat-dxf");
            return Path.Combine(baseDir, "Forge-Flat-DXF");
        }

        public static async Task<FlatDxfResult> Run(ISldWorks app, IModelDoc2 model, string intent, Func<string, string, string, string, Task> emit)
        {
            var res = new FlatDxfResult();
            res.OutputDir = OutputDirFor(model);
            try { Directory.CreateDirectory(res.OutputDir); }
            catch (Exception ex) { res.Error = "Can't create the output folder (" + res.OutputDir + "): " + ex.Message; return res; }

            // ---- gather the parts to consider: an assembly's UNIQUE parts (once each), or the single open part ----
            await emit("Flatten", "finding sheet-metal parts", "run", null);
            var parts = new Dictionary<string, IModelDoc2>(StringComparer.OrdinalIgnoreCase);
            var asm = model as AssemblyDoc;
            if (asm != null)
            {
                object[] comps = asm.GetComponents(false) as object[];
                foreach (var o in comps ?? new object[0])
                {
                    var c = o as Component2; if (c == null) continue;
                    bool sup = false; try { sup = c.IsSuppressed(); } catch { }
                    if (sup) continue;
                    string pp = null; try { pp = c.GetPathName(); } catch { }
                    if (string.IsNullOrEmpty(pp) || parts.ContainsKey(pp)) continue;
                    IModelDoc2 pd = null; try { pd = c.GetModelDoc2() as IModelDoc2; } catch { }
                    if (pd != null && (int)pd.GetType() == (int)swDocumentTypes_e.swDocPART) parts[pp] = pd;
                }
            }
            else if ((int)model.GetType() == (int)swDocumentTypes_e.swDocPART)
            {
                string pp = null; try { pp = model.GetPathName(); } catch { }
                if (!string.IsNullOrEmpty(pp)) parts[pp] = model;
            }
            else { res.Error = "Open a sheet-metal part, or an assembly that contains sheet-metal parts."; return res; }

            // classify (independent of export): which unique parts are sheet metal
            var sheet = new List<KeyValuePair<string, IModelDoc2>>();
            foreach (var kv in parts) { if (IsSheetMetalPart(kv.Value)) sheet.Add(kv); else res.Skipped++; }
            res.SheetMetalParts = sheet.Count;
            await emit("Flatten", null, "done", sheet.Count + " sheet-metal part(s) · " + res.Skipped + " other part(s) skipped");

            if (sheet.Count == 0)
            {
                res.Info = parts.Count == 0
                    ? "No parts found to export."
                    : "No sheet-metal parts here — " + res.Skipped + " part(s) have no flat pattern to export.";
                return res;
            }

            // suppress the DXF/DWG mapping dialog so an export never blocks waiting on a click (headless-safe); restore after
            bool prior = false; bool toggled = false;
            try { prior = app.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDXFDontShowMap); app.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDXFDontShowMap, true); toggled = true; }
            catch { }

            await emit("Flatten", "exporting flat-pattern DXFs", "run", null);
            int i = 0;
            bool fsInsensitive = IsFileSystemCaseInsensitive(res.OutputDir);
            var claimed = new Dictionary<string, string>(fsInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            StringComparison pathCmp = fsInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            foreach (var kv in sheet)
            {
                i++;
                string partName = Path.GetFileNameWithoutExtension(kv.Key);
                string baseName = Sanitize(partName);
                string dxfPath = Path.Combine(res.OutputDir, baseName + ".dxf");
                string uniquePath = dxfPath;
                string priorSrc;
                if (claimed.TryGetValue(uniquePath, out priorSrc) && !string.Equals(priorSrc, kv.Key, pathCmp))
                {
                    int n = 2;
                    string cand = Path.Combine(res.OutputDir, baseName + "-" + n + ".dxf");
                    while (claimed.ContainsKey(cand))
                    {
                        n++;
                        cand = Path.Combine(res.OutputDir, baseName + "-" + n + ".dxf");
                    }
                    uniquePath = cand;
                }
                claimed[uniquePath] = kv.Key;
                dxfPath = uniquePath;
                string diag = null;
                bool ok = false;
                try { ok = ExportPartFlatDxf(kv.Value, dxfPath, out diag); }
                catch (Exception ex) { diag = "ExportToDWG2 threw: " + ex.Message; }

                bool wrote = false; try { var fi = new FileInfo(dxfPath); wrote = fi.Exists && fi.Length > 0; } catch { }
                if (ok && wrote) { res.Exported++; res.Files.Add(dxfPath); }
                else { res.Failed++; res.Diag.Add(partName + ": " + (diag ?? (wrote ? "wrote but export reported failure" : "no file written"))); }

                if (sheet.Count > 8 && (i % 5 == 0 || i == sheet.Count))
                    await emit("Flatten", null, "run", "exported " + res.Exported + "/" + sheet.Count + "…");
            }

            if (toggled) { try { app.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swDXFDontShowMap, prior); } catch { } }

            foreach (var d in res.Diag) await emit(null, null, "done", "▸ " + d);
            await emit("Flatten", null, "done", res.Exported + " DXF(s) written to " + res.OutputDir);

            // VERIFY pass (Rule #6): independently count the .dxf files that actually landed in the folder
            await emit("Sentinel", "verifying the DXF files landed", "run", null);
            int onDisk = 0; try { onDisk = Directory.GetFiles(res.OutputDir, "*.dxf").Length; } catch { }
            await emit("Sentinel", null, "done", onDisk + " DXF file(s) in the folder");

            res.Info = res.Failed == 0
                ? res.Exported + " sheet-metal part(s) exported as a laser-ready flat-pattern DXF -> " + res.OutputDir
                  + (res.Skipped > 0 ? "; " + res.Skipped + " non-sheet-metal part(s) skipped." : ".")
                : res.Exported + " exported, " + res.Failed + " failed"
                  + (res.Skipped > 0 ? ", " + res.Skipped + " skipped (not sheet metal)" : "")
                  + " -> " + res.OutputDir + ". " + string.Join("; ", res.Diag.ToArray());
            return res;
        }

        private const int SheetMetalExportGeometryAndBendLines = 1 | 4;

        private static bool ExportPartFlatDxf(IModelDoc2 partDoc, string dxfPath, out string diag)
        {
            diag = null;
            var part = partDoc as IPartDoc;
            if (part == null) { diag = "not a part document"; return false; }
            string src = null; try { src = partDoc.GetPathName(); } catch { }
            if (string.IsNullOrEmpty(src)) { diag = "part has no saved path (unsaved)"; return false; }

            // flat alignment: output origin + X/Y axes (identity — lay the flat on the XY plane)
            double[] align = new double[12];
            align[3] = 1;   // x-axis = (1,0,0)
            align[7] = 1;   // y-axis = (0,1,0)
            align[11] = 1;

            bool ok;
            try
            {
                ok = part.ExportToDWG2(
                    dxfPath,
                    src,
                    (int)swExportToDWG_e.swExportToDWG_ExportSheetMetal,
                    true,                                                          // ExportToSingleFile
                    align,                                                         // Alignment
                    false,                                                         // IsXDirFlipped
                    false,                                                         // IsYDirFlipped
                    SheetMetalExportGeometryAndBendLines,
                    null);                                                         // Views
            }
            catch (Exception ex) { diag = "ExportToDWG2 threw: " + ex.Message; return false; }
            if (!ok) { diag = "ExportToDWG2 returned false"; return false; }
            bool bendOk = false;
            try { bendOk = EnsureBendLayer(dxfPath); } catch { bendOk = false; }
            if (!bendOk) { diag = "no bend entities (bends on layer 0 on this build)"; return false; }
            return true;
        }

        private static bool EnsureBendLayer(string dxfPath)
        {
            Encoding latin1 = Encoding.GetEncoding("iso-8859-1");
            string original;
            try { original = File.ReadAllText(dxfPath, latin1); }
            catch { return false; }
            if (string.IsNullOrEmpty(original)) return false;
            string newline = original.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = original.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
            bool pendingSectionName = false;
            bool inTables = false;
            bool inEntities = false;
            bool pendingTableName = false;
            string openTable = null;
            bool inLayerEntry = false;
            bool inLtypeEntry = false;
            bool bendPresent = false;
            bool dashedDefined = false;
            int layerEndPair = -1;
            int bendEntityCount = 0;
            for (int i = 0; i + 1 < lines.Length; i += 2)
            {
                string code = lines[i].Trim();
                string value = lines[i + 1].Trim();
                if (code == "0")
                {
                    if (value == "SECTION") pendingSectionName = true;
                    else if (value == "ENDSEC") { inTables = false; inEntities = false; pendingSectionName = false; pendingTableName = false; openTable = null; inLayerEntry = false; inLtypeEntry = false; }
                    else if (value == "TABLE") pendingTableName = true;
                    else if (value == "ENDTAB") { if (openTable == "LAYER" && layerEndPair < 0) layerEndPair = i; openTable = null; pendingTableName = false; inLayerEntry = false; inLtypeEntry = false; }
                    else if (value == "LAYER") { if (inTables && openTable == "LAYER") inLayerEntry = true; }
                    else if (value == "LTYPE") { if (inTables && openTable == "LTYPE") inLtypeEntry = true; }
                    else { pendingTableName = false; inLayerEntry = false; inLtypeEntry = false; }
                }
                else if (code == "2")
                {
                    if (pendingSectionName) { inTables = value == "TABLES"; inEntities = value == "ENTITIES"; pendingSectionName = false; }
                    else if (pendingTableName) { openTable = value; pendingTableName = false; }
                    else if (inLayerEntry && value.Equals("BEND", StringComparison.OrdinalIgnoreCase)) { bendPresent = true; inLayerEntry = false; }
                    else if (inLtypeEntry && value.Equals("DASHED", StringComparison.OrdinalIgnoreCase)) { dashedDefined = true; inLtypeEntry = false; }
                }
                else if (code == "8" && inEntities)
                {
                    if (value.Equals("BEND", StringComparison.OrdinalIgnoreCase)) bendEntityCount++;
                }
            }
            if (bendEntityCount == 0) return false;
            if (bendPresent) return true;
            if (layerEndPair < 0) return false;
            string ltype = dashedDefined ? "DASHED" : "CONTINUOUS";
            var updated = new List<string>(lines.Length + 10);
            for (int i = 0; i < layerEndPair; i++) updated.Add(lines[i]);
            updated.Add("0");
            updated.Add("LAYER");
            updated.Add("2");
            updated.Add("BEND");
            updated.Add("70");
            updated.Add("0");
            updated.Add("62");
            updated.Add("1");
            updated.Add("6");
            updated.Add(ltype);
            for (int i = layerEndPair; i < lines.Length; i++) updated.Add(lines[i]);
            try
            {
                string tmp = dxfPath + ".bendtmp";
                File.WriteAllText(tmp, string.Join(newline, updated), latin1);
                File.Copy(tmp, dxfPath, true);
                try { File.Delete(tmp); } catch { }
            }
            catch { return false; }
            return true;
        }

        // ---- sheet-metal test: the feature tree carries a SheetMetal / FlatPattern / SM-prefixed feature.
        //      Same signal ModelChecker.bas uses (M10). Feature-tree read only; no geometry mutation. ----
        private static bool IsSheetMetalPart(IModelDoc2 partDoc)
        {
            if (partDoc == null) return false;
            try { if ((int)partDoc.GetType() != (int)swDocumentTypes_e.swDocPART) return false; } catch { return false; }
            var f = partDoc.FirstFeature() as Feature;
            while (f != null)
            {
                string tn = ""; try { tn = f.GetTypeName2(); } catch { }
                if (!string.IsNullOrEmpty(tn) &&
                    (tn.IndexOf("SheetMetal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     tn.IndexOf("FlatPattern", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     tn.IndexOf("SMBaseFlange", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     tn.StartsWith("SM", StringComparison.Ordinal)))
                    return true;
                f = f.GetNextFeature() as Feature;
            }
            return false;
        }

        private static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name)) return "part";
            foreach (var ch in Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
            return name;
        }

        private static bool IsFileSystemCaseInsensitive(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".__forge_case_probe__");
                File.WriteAllText(probe, "x");
                try
                {
                    string up = probe.ToUpperInvariant();
                    string lo = probe.ToLowerInvariant();
                    if (up.Equals(lo, StringComparison.Ordinal)) return true;
                    bool hasUpper = false;
                    bool hasLower = false;
                    try { hasUpper = File.Exists(up); } catch { }
                    try { hasLower = File.Exists(lo); } catch { }
                    return hasUpper && hasLower;
                }
                finally { try { File.Delete(probe); } catch { } }
            }
            catch { return true; }
        }
    }
}
