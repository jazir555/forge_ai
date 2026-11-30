using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SolidWorks.Interop.sldworks;

namespace Forge.SolidWorks
{
    public static class ForgeRules
    {
        public const int MaxFiles = 20;
        public const int MaxBodyChars = 4096;
        public const int MaxTotalChars = 24000;
        public const int MaxSectionChars = 8192;

        private static readonly Regex NameRe = new Regex("^[a-z0-9][a-z0-9-_]{0,39}$", RegexOptions.Compiled);

        private sealed class PendingRule
        {
            public string Name;
            public string Body;
        }

        private sealed class RuleSnapshot
        {
            public string Name;
            public string Path;
            public string Body;
            public bool Existed;
        }

        private static string GlobalDir
        {
            get { return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "Forge", "rules"); }
        }

        public static string CurrentProjectKey()
        {
            try
            {
                string active = ResolveActiveProjectKey();
                if (!string.IsNullOrWhiteSpace(active)) return active;
            }
            catch { }
            return "no-project";
        }

        private static string ResolveActiveProjectKey()
        {
            try
            {
                string path = null;
                try
                {
                    var app = SwAddin.SwApp;
                    var doc = app != null ? app.ActiveDoc as IModelDoc2 : null;
                    if (doc != null) path = doc.GetPathName();
                }
                catch { path = null; }
                string keyed = null;
                try { keyed = McpBridge.ProjectKeyForAssembly(path); } catch { keyed = null; }
                if (!string.IsNullOrWhiteSpace(keyed)) return keyed.Trim();
            }
            catch { }
            try
            {
                string fallback = McpBridge.ProjectKey;
                if (!string.IsNullOrWhiteSpace(fallback)) return fallback.Trim();
            }
            catch { }
            return "no-project";
        }

        private static string SafeProjectDirKey(string projectKey)
        {
            try
            {
                string k = (projectKey ?? "").Trim();
                if (k.Length == 0) return "no-project";
                if (string.Equals(k, "no-project", StringComparison.OrdinalIgnoreCase)) return "no-project";
                byte[] hash;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    hash = sha.ComputeHash(Encoding.UTF8.GetBytes(k));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 12; i++) sb.Append(hash[i].ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return sb.ToString();
            }
            catch { return "no-project"; }
        }

        private static string ProjectDir(string projectKey)
        {
            return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "Forge", "rules-projects", SafeProjectDirKey(projectKey));
        }

        private static string ScopeDir(string scope, string projectKey)
        {
            if (string.Equals((scope ?? "").Trim(), "project", StringComparison.OrdinalIgnoreCase))
                return ProjectDir(projectKey ?? CurrentProjectKey());
            return GlobalDir;
        }

        public static JObject BuildPayload()
        {
            try
            {
                return BuildPayloadFor(CurrentProjectKey());
            }
            catch
            {
                try { return new JObject { ["type"] = "rules", ["global"] = new JArray(), ["project"] = new JArray(), ["projectKey"] = "no-project", ["projectName"] = "" }; }
                catch { return new JObject { ["type"] = "rules" }; }
            }
        }

        private static JObject BuildPayloadFor(string projectKey)
        {
            try
            {
                bool tg = false;
                bool tp = false;
                JArray g = ReadScopeArray(GlobalDir, out tg);
                JArray p = ReadScopeArray(ProjectDir(projectKey), out tp);
                string projectName = "";
                try { projectName = CurrentProjectName(); } catch { projectName = ""; }
                JObject payload = new JObject { ["type"] = "rules", ["global"] = g, ["project"] = p, ["projectKey"] = SafeProjectDirKey(projectKey), ["projectName"] = (projectName ?? "") };
                if (tg || tp)
                {
                    payload["truncated"] = true;
                    payload["status"] = "Some rules were truncated to caps on read; save again to persist the truncated form.";
                }
                return payload;
            }
            catch
            {
                try { return new JObject { ["type"] = "rules", ["global"] = new JArray(), ["project"] = new JArray(), ["projectKey"] = SafeProjectDirKey(projectKey), ["projectName"] = "" }; }
                catch { return new JObject { ["type"] = "rules" }; }
            }
        }

        private static string ResolveActiveAssemblyPath()
        {
            try
            {
                try
                {
                    var app = SwAddin.SwApp;
                    var doc = app != null ? app.ActiveDoc as IModelDoc2 : null;
                    if (doc != null) return doc.GetPathName();
                }
                catch { }
                return null;
            }
            catch { return null; }
        }

        private static string ProjectNameForPath(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return "";
                string p = path.Trim();
                string file = null;
                try { file = Path.GetFileNameWithoutExtension(p); } catch { file = null; }
                if (!string.IsNullOrWhiteSpace(file)) return file.Trim();
                string t = p;
                try { t = p.Replace('/', '\\').TrimEnd('\\'); } catch { t = p; }
                if (string.IsNullOrWhiteSpace(t)) return "";
                string d = null;
                try { d = Path.GetFileName(t); } catch { d = null; }
                if (!string.IsNullOrWhiteSpace(d)) return d.Trim();
                try
                {
                    string n = new DirectoryInfo(t).Name;
                    if (!string.IsNullOrWhiteSpace(n)) return n.Trim();
                }
                catch { }
                return "";
            }
            catch { return ""; }
        }

        private static string CurrentProjectName()
        {
            try
            {
                string path = ResolveActiveAssemblyPath();
                string n = ProjectNameForPath(path);
                return n ?? "";
            }
            catch { return ""; }
        }

        public static string TrySave(string scope, JToken rulesToken, out JObject payload)
        {
            payload = null;
            try
            {
                string s = (scope ?? "").Trim().ToLowerInvariant();
                if (s != "global" && s != "project")
                    return "Rule scope must be \"global\" or \"project\" — nothing saved.";
                if (rulesToken == null || rulesToken.Type == JTokenType.Null || rulesToken.Type == JTokenType.Undefined)
                    return "Rules must be sent as an array — nothing saved.";
                JArray arr = rulesToken as JArray;
                if (arr == null)
                    return "Rules must be sent as an array — nothing saved.";
                string projectKey = CurrentProjectKey();
                string dir = ScopeDir(s, projectKey);
                List<PendingRule> pendings = new List<PendingRule>();
                List<string> deletes = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int index = 0;
                foreach (JToken item in arr)
                {
                    index++;
                    JObject o = item as JObject;
                    if (o == null)
                        return "Rule #" + index + " must be an object with a name — nothing saved.";
                    bool isDelete = GetDeleteFlag(o);
                    string rawName = GetFirstString(o, "name");
                    string name = NormalizeName(rawName);
                    if (string.IsNullOrEmpty(name))
                    {
                        string shown = (rawName ?? "").Trim();
                        if (shown.Length == 0)
                            return "Rule #" + index + " needs a name (a-z, 0-9, - or _, up to 40 chars) — nothing saved.";
                        return "Rule '" + Bound(shown, 60) + "' must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars) — nothing saved.";
                    }
                    if (!NameRe.IsMatch(name))
                        return "Rule '" + name + "' must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars) — nothing saved.";
                    if (!seen.Add(name))
                        return "Duplicate rule '" + name + "' — names are case-insensitive and must be unique. Nothing saved.";
                    if (isDelete)
                    {
                        deletes.Add(name);
                        continue;
                    }
                    string body = GetFirstString(o, "body") ?? "";
                    if (body.Length > MaxBodyChars)
                        return "Rule '" + name + "' body is too long (" + body.Length + " chars, cap is 4096) — shorten it, then save again.";
                    pendings.Add(new PendingRule { Name = name, Body = body });
                }
                bool dummyTrunc = false;
                Dictionary<string, string> existing = ReadScopeMap(dir, out dummyTrunc);
                Dictionary<string, string> finalSet = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, string> kv in existing)
                {
                    bool removed = false;
                    foreach (string d in deletes)
                    {
                        if (string.Equals(kv.Key, d, StringComparison.OrdinalIgnoreCase)) { removed = true; break; }
                    }
                    if (!removed) finalSet[kv.Key] = kv.Value;
                }
                foreach (PendingRule p in pendings) finalSet[p.Name] = p.Body;
                if (finalSet.Count > MaxFiles)
                    return "Too many rules (" + finalSet.Count + ", cap is 20 per scope) — remove some, then save again.";
                long total = 0;
                foreach (KeyValuePair<string, string> kv in finalSet) total += (kv.Value ?? "").Length;
                if (total > MaxTotalChars)
                    return "Rules total " + total + " chars, cap is 24000 per scope — shorten or remove some, then save again.";
                bool dirExisted = false;
                try { dirExisted = Directory.Exists(dir); } catch { dirExisted = false; }
                try
                {
                    Directory.CreateDirectory(dir);
                }
                catch (Exception ex)
                {
                    return "Couldn't save rules (" + Bound(ex.Message, 200) + ") — try again.";
                }
                Dictionary<string, RuleSnapshot> snapshots = new Dictionary<string, RuleSnapshot>(StringComparer.OrdinalIgnoreCase);
                string snapshotError = null;
                try
                {
                    HashSet<string> affected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string d in deletes) affected.Add(d);
                    foreach (PendingRule p in pendings) affected.Add(p.Name);
                    foreach (string name in affected)
                    {
                        string found = FindRuleFile(dir, name);
                        if (found != null)
                        {
                            string body;
                            try { body = File.ReadAllText(found); }
                            catch (Exception ex) { snapshotError = "Couldn't save rules (" + Bound(ex.Message, 200) + ") — try again."; break; }
                            snapshots[name] = new RuleSnapshot { Name = name, Path = found, Body = body, Existed = true };
                        }
                        else
                        {
                            snapshots[name] = new RuleSnapshot { Name = name, Path = Path.Combine(dir, name + ".md"), Body = null, Existed = false };
                        }
                    }
                }
                catch (Exception ex) { snapshotError = "Couldn't save rules (" + Bound(ex.Message, 200) + ") — try again."; }
                if (snapshotError != null)
                {
                    payload = BuildPayloadFor(projectKey);
                    return snapshotError;
                }
                try
                {
                    foreach (string d in deletes) DeleteRuleFile(dir, d);
                    foreach (PendingRule p in pendings) WriteRuleFileAtomic(dir, p.Name, p.Body);
                }
                catch (Exception ex)
                {
                    try { RollbackRuleWrites(dir, snapshots, dirExisted); } catch { }
                    return "Couldn't save rules (" + Bound(ex.Message, 200) + ") — try again.";
                }
                payload = BuildPayloadFor(projectKey);
                return null;
            }
            catch (Exception ex)
            {
                payload = null;
                return "Couldn't save rules (" + Bound(ex.Message, 200) + ") — try again.";
            }
        }

        public static string ContextSection()
        {
            try
            {
                bool dummyA = false;
                bool dummyB = false;
                Dictionary<string, string> g = ReadScopeMap(GlobalDir, out dummyA);
                Dictionary<string, string> p = ReadScopeMap(ProjectDir(CurrentProjectKey()), out dummyB);
                if (g.Count == 0 && p.Count == 0) return "";
                StringBuilder sb = new StringBuilder();
                sb.Append("## Project rules (always loaded)");
                if (AppendScope(sb, "global", g)) return sb.ToString();
                AppendScope(sb, "project", p);
                return sb.ToString();
            }
            catch { return ""; }
        }

        private static bool AppendScope(StringBuilder sb, string scope, Dictionary<string, string> map)
        {
            try
            {
                List<string> names = new List<string>(map.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string n in names)
                {
                    string chunk = "\n\n### " + scope + " / " + n + "\n" + (map[n] ?? "");
                    if (sb.Length + chunk.Length <= MaxSectionChars) { sb.Append(chunk); continue; }
                    string marker = "… (truncated)";
                    int room = MaxSectionChars - sb.Length;
                    if (room > marker.Length) sb.Append(chunk.Substring(0, room - marker.Length) + marker);
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static JArray ReadScopeArray(string dir, out bool truncated)
        {
            truncated = false;
            JArray arr = new JArray();
            try
            {
                bool tm = false;
                Dictionary<string, string> map = ReadScopeMap(dir, out tm);
                if (tm) truncated = true;
                List<string> names = new List<string>(map.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);
                foreach (string n in names) arr.Add(new JObject { ["name"] = n, ["body"] = map[n] ?? "" });
            }
            catch { }
            return arr;
        }

        private static Dictionary<string, string> ReadScopeMap(string dir, out bool truncated)
        {
            truncated = false;
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return map;
                string[] files;
                try { files = Directory.GetFiles(dir, "*.md"); }
                catch { return map; }
                foreach (string f in files)
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(f) ?? "";
                        string norm = NormalizeName(baseName);
                        if (string.IsNullOrEmpty(norm) || !NameRe.IsMatch(norm)) continue;
                        if (map.ContainsKey(norm)) continue;
                        string text = File.ReadAllText(f) ?? "";
                        if (text.Length > MaxBodyChars) { text = text.Substring(0, MaxBodyChars); truncated = true; }
                        map[norm] = text;
                    }
                    catch { }
                }
            }
            catch { }
            return map;
        }

        private static string FindRuleFile(string dir, string name)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(name)) return null;
                string direct = Path.Combine(dir, name + ".md");
                try { if (File.Exists(direct)) return direct; } catch { }
                try
                {
                    if (!Directory.Exists(dir)) return null;
                    string[] files = Directory.GetFiles(dir, "*.md");
                    foreach (string f in files)
                    {
                        try
                        {
                            string baseName = Path.GetFileNameWithoutExtension(f) ?? "";
                            if (string.Equals(NormalizeName(baseName), name, StringComparison.OrdinalIgnoreCase)) return f;
                        }
                        catch { }
                    }
                }
                catch { }
                return null;
            }
            catch { return null; }
        }

        private static void RollbackRuleWrites(string dir, Dictionary<string, RuleSnapshot> snapshots, bool dirExisted)
        {
            try
            {
                if (snapshots != null)
                {
                    foreach (KeyValuePair<string, RuleSnapshot> kv in snapshots)
                    {
                        try
                        {
                            RuleSnapshot s = kv.Value;
                            if (s == null) continue;
                            if (s.Existed)
                            {
                                if (s.Body != null && !string.IsNullOrEmpty(s.Path))
                                {
                                    try
                                    {
                                        string parent = null;
                                        try { parent = Path.GetDirectoryName(s.Path); } catch { parent = null; }
                                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                                    }
                                    catch { }
                                    try { File.WriteAllText(s.Path, s.Body ?? ""); } catch { }
                                }
                            }
                            else
                            {
                                try
                                {
                                    string cur = FindRuleFile(dir, kv.Key);
                                    if (cur != null) { try { File.Delete(cur); } catch { } }
                                    else
                                    {
                                        string direct = Path.Combine(dir, kv.Key + ".md");
                                        try { if (File.Exists(direct)) File.Delete(direct); } catch { }
                                    }
                                }
                                catch { }
                                try
                                {
                                    if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                                    {
                                        string[] leftovers = Directory.GetFiles(dir, kv.Key + ".md.*");
                                        foreach (string f in leftovers)
                                        {
                                            try { if (f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) File.Delete(f); } catch { }
                                        }
                                    }
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }
                }
                try
                {
                    if (!dirExisted && !string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    {
                        string[] files = null;
                        string[] subdirs = null;
                        try { files = Directory.GetFiles(dir); } catch { files = null; }
                        try { subdirs = Directory.GetDirectories(dir); } catch { subdirs = null; }
                        if ((files == null || files.Length == 0) && (subdirs == null || subdirs.Length == 0))
                        {
                            try { Directory.Delete(dir); } catch { }
                        }
                    }
                }
                catch { }
            }
            catch { }
        }

        private static void DeleteRuleFile(string dir, string name)
        {
            string direct = Path.Combine(dir, name + ".md");
            try
            {
                if (File.Exists(direct)) { File.Delete(direct); return; }
            }
            catch { throw; }
            try
            {
                if (!Directory.Exists(dir)) return;
                string[] files = Directory.GetFiles(dir, "*.md");
                foreach (string f in files)
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(f) ?? "";
                        if (string.Equals(NormalizeName(baseName), name, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(f); } catch { throw; }
                            return;
                        }
                    }
                    catch { }
                }
            }
            catch { throw; }
        }

        private static readonly object SweepLock = new object();
        private static readonly HashSet<string> SweptKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static void SweepStaleTmpOnce(string dest)
        {
            try
            {
                if (string.IsNullOrEmpty(dest)) return;
                string dir = null;
                string baseName = null;
                try { dir = Path.GetDirectoryName(dest); } catch { return; }
                try { baseName = Path.GetFileName(dest); } catch { return; }
                if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(baseName)) return;
                string key = null;
                try { key = Path.GetFullPath(dest); } catch { key = dest; }
                lock (SweepLock)
                {
                    try { if (!SweptKeys.Add(key)) return; } catch { return; }
                }
                string[] files = null;
                try { files = Directory.GetFiles(dir, baseName + ".*"); } catch { return; }
                if (files == null) return;
                int limit = files.Length < 64 ? files.Length : 64;
                int removed = 0;
                for (int i = 0; i < limit && removed < 32; i++)
                {
                    try
                    {
                        string f = files[i];
                        if (string.IsNullOrEmpty(f)) continue;
                        if (!f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                        DateTime w = File.GetLastWriteTimeUtc(f);
                        if (DateTime.UtcNow - w < TimeSpan.FromHours(24)) continue;
                        File.Delete(f);
                        removed++;
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void WriteRuleFileAtomic(string dir, string name, string body)
        {
            string dest = Path.Combine(dir, name + ".md");
            SweepStaleTmpOnce(dest);
            string tmp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, body ?? "");
                try
                {
                    if (File.Exists(dest)) File.Replace(tmp, dest, null);
                    else File.Move(tmp, dest);
                }
                catch
                {
                    File.Copy(tmp, dest, true);
                    try { File.Delete(tmp); } catch { }
                }
            }
            catch
            {
                try { File.Delete(tmp); } catch { }
                throw;
            }
        }

        private static string NormalizeName(string raw)
        {
            try
            {
                if (raw == null) return null;
                string s = raw.Trim();
                if (s.StartsWith("/")) s = s.Substring(1);
                s = s.Trim();
                if (s.Length == 0) return null;
                return s;
            }
            catch { return null; }
        }

        private static string GetFirstString(JObject o, params string[] keys)
        {
            try
            {
                foreach (string k in keys)
                {
                    try
                    {
                        JToken t = o[k];
                        if (t == null || t.Type == JTokenType.Null || t.Type == JTokenType.Undefined) continue;
                        if (t.Type == JTokenType.String) return (string)t ?? "";
                        if (t.Type == JTokenType.Integer || t.Type == JTokenType.Float || t.Type == JTokenType.Boolean)
                            return t.ToString();
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        private static bool GetDeleteFlag(JObject o)
        {
            try
            {
                JToken t = o["delete"];
                if (t == null || t.Type == JTokenType.Null || t.Type == JTokenType.Undefined) return false;
                if (t.Type == JTokenType.Boolean) return (bool)t;
                if (t.Type == JTokenType.Integer) return Convert.ToInt64((object)t) != 0;
                if (t.Type == JTokenType.Float) return Convert.ToDouble((object)t) != 0;
                if (t.Type == JTokenType.String)
                {
                    string s = ((string)t ?? "").Trim().ToLowerInvariant();
                    return s == "1" || s == "true" || s == "yes" || s == "on";
                }
                try { return Convert.ToBoolean((object)t); } catch { return false; }
            }
            catch { return false; }
        }

        private static string Bound(string s, int max)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return "unexpected error";
                s = s.Trim();
                return s.Length <= max ? s : s.Substring(0, max) + "…";
            }
            catch { return "unexpected error"; }
        }
    }
}
