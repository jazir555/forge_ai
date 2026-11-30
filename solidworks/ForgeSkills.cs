using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    public static class ForgeSkills
    {
        public const int MaxSkills = 50;
        public const int MaxDescriptionChars = 200;
        public const int MaxBodyChars = 16384;
        public const int MaxSectionChars = 8192;

        private static readonly Regex NameRe = new Regex("^[a-z0-9][a-z0-9-_]{0,39}$", RegexOptions.Compiled);

        private sealed class PendingSkill
        {
            public string Name;
            public string Description;
            public string Body;
        }

        private sealed class SkillSnapshot
        {
            public string Name;
            public string Path;
            public string Body;
            public bool Existed;
        }

        private static string SkillsDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "skills"); }
        }

        private static string AgentDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "agent"); }
        }

        public static string SafeName(string name)
        {
            try
            {
                string s = (name ?? "").Trim().ToLowerInvariant();
                if (s.Length == 0) return "";
                if (!NameRe.IsMatch(s)) return "";
                return s;
            }
            catch { return ""; }
        }

        public static string SafeSid(string sid)
        {
            try { return McpBuild.SafeSid(sid); }
            catch { return "default"; }
        }

        public static JObject Payload()
        {
            try { return Payload("default"); }
            catch
            {
                try { return new JObject { ["type"] = "skills", ["skills"] = new JArray(), ["loaded"] = new JArray() }; }
                catch { return new JObject { ["type"] = "skills" }; }
            }
        }

        public static JObject Payload(string sid)
        {
            try
            {
                string s = SafeSid(sid);
                bool truncated = false;
                Dictionary<string, PendingSkill> map = ReadAllMap(out truncated);
                List<string> names = new List<string>(map.Keys);
                names.Sort(StringComparer.OrdinalIgnoreCase);
                JArray arr = new JArray();
                foreach (string n in names)
                {
                    try
                    {
                        string body = map[n].Body ?? "";
                        if (body.Length > MaxBodyChars) { body = body.Substring(0, MaxBodyChars); truncated = true; }
                        arr.Add(new JObject { ["name"] = n, ["description"] = map[n].Description ?? "", ["body"] = body });
                    }
                    catch { }
                }
                JArray loaded = new JArray();
                try { foreach (string n in LoadedNames(s)) loaded.Add(n); } catch { }
                JObject payload = new JObject { ["type"] = "skills", ["skills"] = arr, ["loaded"] = loaded, ["sid"] = s };
                if (truncated)
                {
                    payload["truncated"] = true;
                    payload["status"] = "Some skills were truncated to caps on read; save again to persist the truncated form.";
                }
                return payload;
            }
            catch
            {
                try { return new JObject { ["type"] = "skills", ["skills"] = new JArray(), ["loaded"] = new JArray() }; }
                catch { return new JObject { ["type"] = "skills" }; }
            }
        }

        public static JObject TrySave(JToken skills, out string error)
        {
            error = null;
            try
            {
                if (skills == null || skills.Type == JTokenType.Null || skills.Type == JTokenType.Undefined)
                {
                    error = "Skills must be sent as an array — nothing saved.";
                    return Payload();
                }
                JArray arr = skills as JArray;
                if (arr == null)
                {
                    error = "Skills must be sent as an array — nothing saved.";
                    return Payload();
                }
                List<PendingSkill> pendings = new List<PendingSkill>();
                List<string> deletes = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int index = 0;
                foreach (JToken item in arr)
                {
                    index++;
                    JObject o = item as JObject;
                    if (o == null)
                    {
                        error = "Skill #" + index + " must be an object with a name — nothing saved.";
                        return Payload();
                    }
                    bool isDelete = GetDeleteFlag(o);
                    string rawName = GetString(o, "name");
                    string name = (rawName ?? "").Trim().ToLowerInvariant();
                    if (string.IsNullOrEmpty(name) || !NameRe.IsMatch(name))
                    {
                        string shown = (rawName ?? "").Trim();
                        if (shown.Length == 0)
                        {
                            error = "Skill #" + index + " needs a name (a-z, 0-9, - or _, up to 40 chars) — nothing saved.";
                            return Payload();
                        }
                        error = "Skill '" + Bound(shown, 60) + "' must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars) — nothing saved.";
                        return Payload();
                    }
                    if (!seen.Add(name))
                    {
                        error = "Duplicate skill '" + name + "' — names are case-insensitive and must be unique. Nothing saved.";
                        return Payload();
                    }
                    if (isDelete)
                    {
                        deletes.Add(name);
                        continue;
                    }
                    string desc = (GetString(o, "description") ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                    if (desc.Length > MaxDescriptionChars)
                    {
                        error = "Skill '" + name + "' description is too long (" + desc.Length + " chars, cap is 200) — shorten it, then save again.";
                        return Payload();
                    }
                    string body = GetString(o, "body") ?? "";
                    if (body.Length > MaxBodyChars)
                    {
                        error = "Skill '" + name + "' body is too long (" + body.Length + " chars, cap is 16384) — shorten it, then save again.";
                        return Payload();
                    }
                    pendings.Add(new PendingSkill { Name = name, Description = desc, Body = body });
                }
                bool dummyTrunc = false;
                Dictionary<string, PendingSkill> existing = ReadAllMap(out dummyTrunc);
                Dictionary<string, PendingSkill> finalSet = new Dictionary<string, PendingSkill>(StringComparer.OrdinalIgnoreCase);
                foreach (string d in deletes)
                {
                    try { if (existing.ContainsKey(d)) existing.Remove(d); } catch { }
                }
                foreach (KeyValuePair<string, PendingSkill> kv in existing) finalSet[kv.Key] = kv.Value;
                foreach (PendingSkill p in pendings) finalSet[p.Name] = p;
                if (finalSet.Count > MaxSkills)
                {
                    error = "Too many skills (" + finalSet.Count + ", cap is 50) — remove some, then save again.";
                    return Payload();
                }
                bool skillsDirExisted = false;
                try { skillsDirExisted = Directory.Exists(SkillsDir); } catch { skillsDirExisted = false; }
                try { Directory.CreateDirectory(SkillsDir); }
                catch (Exception ex)
                {
                    error = "Couldn't save skills (" + Bound(ex.Message, 200) + ") — try again.";
                    return Payload();
                }
                Dictionary<string, SkillSnapshot> snapshots = new Dictionary<string, SkillSnapshot>(StringComparer.OrdinalIgnoreCase);
                string snapshotError = null;
                try
                {
                    HashSet<string> affected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string d in deletes) affected.Add(d);
                    foreach (PendingSkill p in pendings) affected.Add(p.Name);
                    foreach (string name in affected)
                    {
                        string found = FindSkillFile(name);
                        if (found != null)
                        {
                            string body;
                            try { body = File.ReadAllText(found); }
                            catch (Exception ex) { snapshotError = "Couldn't save skills (" + Bound(ex.Message, 200) + ") — try again."; break; }
                            snapshots[name] = new SkillSnapshot { Name = name, Path = found, Body = body, Existed = true };
                        }
                        else
                        {
                            snapshots[name] = new SkillSnapshot { Name = name, Path = SkillFile(name), Body = null, Existed = false };
                        }
                    }
                }
                catch (Exception ex) { snapshotError = "Couldn't save skills (" + Bound(ex.Message, 200) + ") — try again."; }
                if (snapshotError != null)
                {
                    error = snapshotError;
                    return Payload();
                }
                try
                {
                    foreach (string d in deletes) DeleteSkillDir(d);
                    foreach (PendingSkill p in pendings) WriteSkillFileAtomic(p.Name, p.Description, p.Body);
                }
                catch (Exception ex)
                {
                    try { RollbackSkillWrites(snapshots, skillsDirExisted); } catch { }
                    error = "Couldn't save skills (" + Bound(ex.Message, 200) + ") — try again.";
                    return Payload();
                }
                error = null;
                return Payload();
            }
            catch (Exception ex)
            {
                error = "Couldn't save skills (" + Bound(ex.Message, 200) + ") — try again.";
                try { return Payload(); }
                catch { return new JObject { ["type"] = "skills" }; }
            }
        }

        public static JObject Load(string sid, string name, out string error)
        {
            error = null;
            try
            {
                string s = SafeSid(sid);
                string n = SafeName(name);
                if (string.IsNullOrEmpty(n))
                {
                    error = "Skill name must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars).";
                    return null;
                }
                bool dummyTrunc2 = false;
                Dictionary<string, PendingSkill> map = ReadAllMap(out dummyTrunc2);
                if (!map.ContainsKey(n))
                {
                    error = "Skill '" + n + "' not found — list skills to see what's saved.";
                    return null;
                }
                string desc = map[n].Description ?? "";
                string body = map[n].Body ?? "";
                if (body.Length > MaxBodyChars) body = body.Substring(0, MaxBodyChars);
                string persistError = null;
                try
                {
                    string appendError = null;
                    if (!AppendLoaded(s, n, out appendError)) persistError = appendError;
                }
                catch { }
                error = null;
                JObject loaded = new JObject
                {
                    ["type"] = "skill",
                    ["sid"] = s,
                    ["name"] = n,
                    ["description"] = desc,
                    ["body"] = body,
                    ["status"] = "loaded",
                    ["note"] = "Loaded skill '" + n + "' for this session."
                };
                if (!string.IsNullOrEmpty(persistError))
                {
                    try
                    {
                        string pn = persistError.Trim();
                        if (pn.Length > 200) pn = pn.Substring(0, 200) + "…";
                        loaded["persistNote"] = pn;
                    }
                    catch { }
                }
                return loaded;
            }
            catch (Exception ex)
            {
                error = "Couldn't load skill (" + Bound(ex.Message, 200) + ") — try again.";
                return null;
            }
        }

        public static string LoadedSection(string sid)
        {
            try
            {
                List<string> names = LoadedNames(sid);
                if (names.Count == 0) return "";
                bool dummyTrunc3 = false;
                Dictionary<string, PendingSkill> map = ReadAllMap(out dummyTrunc3);
                StringBuilder sb = new StringBuilder();
                sb.Append("## Loaded skills (session skills the user enabled)");
                int appended = 0;
                foreach (string n in names)
                {
                    try
                    {
                        if (!map.ContainsKey(n)) continue;
                        string desc = map[n].Description ?? "";
                        string body = map[n].Body ?? "";
                        string chunk = "\n\n### " + n + "\n" + desc + "\n" + body;
                        if (sb.Length + chunk.Length <= MaxSectionChars) { sb.Append(chunk); appended++; continue; }
                        string marker = "… (truncated)";
                        int room = MaxSectionChars - sb.Length;
                        if (room > marker.Length + 8) { sb.Append(chunk.Substring(0, room - marker.Length) + marker); appended++; }
                        break;
                    }
                    catch { }
                }
                if (appended == 0) return "";
                string section = sb.ToString();
                if (section.Length > MaxSectionChars) section = section.Substring(0, MaxSectionChars);
                return section;
            }
            catch { return ""; }
        }

        private static Dictionary<string, PendingSkill> ReadAllMap(out bool truncated)
        {
            truncated = false;
            Dictionary<string, PendingSkill> map = new Dictionary<string, PendingSkill>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string dir = SkillsDir;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return map;
                string[] dirs;
                try { dirs = Directory.GetDirectories(dir); }
                catch { return map; }
                foreach (string sub in dirs)
                {
                    try
                    {
                        string baseName = Path.GetFileName(sub) ?? "";
                        string norm = SafeName(baseName);
                        if (string.IsNullOrEmpty(norm)) continue;
                        if (map.ContainsKey(norm)) continue;
                        string file = Path.Combine(sub, "SKILL.md");
                        if (!File.Exists(file)) continue;
                        string text = File.ReadAllText(file) ?? "";
                        string desc;
                        string body;
                        TryParseFile(text, out desc, out body);
                        if (body.Length > MaxBodyChars) { body = body.Substring(0, MaxBodyChars); truncated = true; }
                        if (desc.Length > MaxDescriptionChars) { desc = desc.Substring(0, MaxDescriptionChars); truncated = true; }
                        map[norm] = new PendingSkill { Name = norm, Description = desc, Body = body };
                    }
                    catch { }
                }
            }
            catch { }
            return map;
        }

        private static void TryParseFile(string text, out string description, out string body)
        {
            description = "";
            body = "";
            try
            {
                string t = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n");
                string[] lines = t.Split('\n');
                if (lines.Length >= 4 && lines[0].Trim() == "---")
                {
                    int close = -1;
                    for (int i = 1; i < lines.Length; i++)
                    {
                        if (lines[i].Trim() == "---") { close = i; break; }
                    }
                    if (close >= 0)
                    {
                        for (int i = 1; i < close; i++)
                        {
                            try
                            {
                                string line = lines[i] ?? "";
                                if (line.Trim().Length == 0) continue;
                                int colon = line.IndexOf(':');
                                if (colon < 0) continue;
                                string key = line.Substring(0, colon).Trim();
                                if (!string.Equals(key, "description", StringComparison.OrdinalIgnoreCase)) continue;
                                description = Unquote(line.Substring(colon + 1).Trim());
                            }
                            catch { }
                        }
                        StringBuilder sb = new StringBuilder();
                        for (int i = close + 1; i < lines.Length; i++)
                        {
                            if (sb.Length > 0) sb.Append("\n");
                            sb.Append(lines[i]);
                        }
                        body = sb.ToString().Trim('\n');
                        return;
                    }
                }
                body = (text ?? "").Trim('\r', '\n');
            }
            catch
            {
                try { body = (text ?? ""); } catch { body = ""; }
            }
        }

        private static string Unquote(string value)
        {
            try
            {
                if (value == null) return "";
                string v = value.Trim();
                if (v.Length >= 2 && v[0] == '\'' && v[v.Length - 1] == '\'')
                {
                    return v.Substring(1, v.Length - 2).Replace("''", "'");
                }
                if (v.Length >= 2 && v[0] == '"' && v[v.Length - 1] == '"')
                {
                    string inner = v.Substring(1, v.Length - 2);
                    StringBuilder sb = new StringBuilder(inner.Length);
                    for (int i = 0; i < inner.Length; i++)
                    {
                        char c = inner[i];
                        if (c == '\\' && i + 1 < inner.Length)
                        {
                            char n = inner[i + 1];
                            if (n == '"' || n == '\\')
                            {
                                sb.Append(n);
                                i++;
                                continue;
                            }
                        }
                        sb.Append(c);
                    }
                    return sb.ToString();
                }
                return v;
            }
            catch { return value ?? ""; }
        }

        private static bool NeedsYamlQuotes(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            if (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[value.Length - 1])) return true;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == ':' || c == '#' || c == '[' || c == ']' || c == '{' || c == '}' || c == ',' || c == '&' || c == '*' || c == '?' || c == '|' || c == '-' || c == '<' || c == '>' || c == '=' || c == '!' || c == '%' || c == '@' || c == '`' || c == '"' || c == '\\')
                    return true;
            }
            return false;
        }

        private static string QuoteYamlValue(string value)
        {
            string v = value ?? "";
            if (!NeedsYamlQuotes(v)) return v;
            return "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string SkillFile(string name)
        {
            try { return Path.Combine(SkillsDir, name, "SKILL.md"); }
            catch { return null; }
        }

        private static string FindSkillFile(string name)
        {
            try
            {
                if (string.IsNullOrEmpty(name)) return null;
                string direct = SkillFile(name);
                try { if (!string.IsNullOrEmpty(direct) && File.Exists(direct)) return direct; } catch { }
                try
                {
                    if (string.IsNullOrEmpty(SkillsDir) || !Directory.Exists(SkillsDir)) return null;
                    string[] dirs = Directory.GetDirectories(SkillsDir);
                    foreach (string sub in dirs)
                    {
                        try
                        {
                            string baseName = Path.GetFileName(sub) ?? "";
                            if (!string.Equals(SafeName(baseName), name, StringComparison.OrdinalIgnoreCase)) continue;
                            string cand = Path.Combine(sub, "SKILL.md");
                            try { if (File.Exists(cand)) return cand; } catch { }
                        }
                        catch { }
                    }
                }
                catch { }
                return null;
            }
            catch { return null; }
        }

        private static void RollbackSkillWrites(Dictionary<string, SkillSnapshot> snapshots, bool dirExisted)
        {
            try
            {
                if (snapshots != null)
                {
                    foreach (KeyValuePair<string, SkillSnapshot> kv in snapshots)
                    {
                        try
                        {
                            SkillSnapshot s = kv.Value;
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
                                    string cur = FindSkillFile(kv.Key);
                                    if (cur != null)
                                    {
                                        string parent = null;
                                        try { parent = Path.GetDirectoryName(cur); } catch { parent = null; }
                                        if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                                        {
                                            try
                                            {
                                                string[] leftovers = Directory.GetFiles(parent, "SKILL.md.*");
                                                foreach (string f in leftovers)
                                                {
                                                    try { if (f.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) File.Delete(f); } catch { }
                                                }
                                            }
                                            catch { }
                                            try { Directory.Delete(parent, true); } catch { }
                                        }
                                    }
                                    else
                                    {
                                        string expect = SkillFile(kv.Key);
                                        if (!string.IsNullOrEmpty(expect))
                                        {
                                            string parent = null;
                                            try { parent = Path.GetDirectoryName(expect); } catch { parent = null; }
                                            if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                                            {
                                                try { Directory.Delete(parent, true); } catch { }
                                            }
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
                    if (!dirExisted && !string.IsNullOrEmpty(SkillsDir) && Directory.Exists(SkillsDir))
                    {
                        string[] files = null;
                        string[] subdirs = null;
                        try { files = Directory.GetFiles(SkillsDir); } catch { files = null; }
                        try { subdirs = Directory.GetDirectories(SkillsDir); } catch { subdirs = null; }
                        if ((files == null || files.Length == 0) && (subdirs == null || subdirs.Length == 0))
                        {
                            try { Directory.Delete(SkillsDir); } catch { }
                        }
                    }
                }
                catch { }
            }
            catch { }
        }

        private static void DeleteSkillDir(string name)
        {
            try
            {
                string dir = SkillsDir;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
                string direct = Path.Combine(dir, name);
                if (Directory.Exists(direct))
                {
                    try { Directory.Delete(direct, true); return; }
                    catch { throw; }
                }
                string[] dirs;
                try { dirs = Directory.GetDirectories(dir); }
                catch { throw; }
                foreach (string sub in dirs)
                {
                    try
                    {
                        string baseName = Path.GetFileName(sub) ?? "";
                        if (string.Equals(SafeName(baseName), name, StringComparison.OrdinalIgnoreCase))
                        {
                            try { Directory.Delete(sub, true); } catch { throw; }
                            return;
                        }
                    }
                    catch { throw; }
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

        private static void WriteSkillFileAtomic(string name, string description, string body)
        {
            string dest = SkillFile(name);
            if (string.IsNullOrEmpty(dest)) throw new IOException("bad skill path");
            SweepStaleTmpOnce(dest);
            string tmp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                try { Directory.CreateDirectory(Path.GetDirectoryName(dest)); }
                catch { throw; }
                string content = "---\ndescription: " + QuoteYamlValue(description ?? "") + "\n---\n" + (body ?? "");
                File.WriteAllText(tmp, content);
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

        private static string LoadedPath(string sid)
        {
            try { return Path.Combine(AgentDir, SafeSid(sid) + ".skills.json"); }
            catch { return null; }
        }

        private static List<string> LoadedNames(string sid)
        {
            List<string> result = new List<string>();
            try
            {
                string s = SafeSid(sid);
                string p = LoadedPath(s);
                if (string.IsNullOrEmpty(p) || !File.Exists(p)) return result;
                JArray arr = null;
                try { arr = JArray.Parse(File.ReadAllText(p)); }
                catch { return result; }
                if (arr == null) return result;
                bool dummyTrunc4 = false;
                Dictionary<string, PendingSkill> map = ReadAllMap(out dummyTrunc4);
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (JToken t in arr)
                {
                    try
                    {
                        if (t == null || t.Type != JTokenType.String) continue;
                        string n = SafeName((string)t);
                        if (string.IsNullOrEmpty(n)) continue;
                        if (!map.ContainsKey(n)) continue;
                        if (!seen.Add(n)) continue;
                        result.Add(n);
                    }
                    catch { }
                }
            }
            catch { }
            return result;
        }

        private static bool AppendLoaded(string sid, string name, out string error)
        {
            error = null;
            try
            {
                string p = LoadedPath(sid);
                if (string.IsNullOrEmpty(p))
                {
                    error = "Couldn't persist loaded skills (bad session id) — reload the skill if it disappears.";
                    return false;
                }
                List<string> cur = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    if (File.Exists(p))
                    {
                        JArray arr = JArray.Parse(File.ReadAllText(p));
                        if (arr != null)
                        {
                            foreach (JToken t in arr)
                            {
                                try
                                {
                                    if (t == null || t.Type != JTokenType.String) continue;
                                    string n = SafeName((string)t);
                                    if (string.IsNullOrEmpty(n)) continue;
                                    if (seen.Add(n)) cur.Add(n);
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
                if (seen.Contains(name)) return true;
                cur.Add(name);
                try { Directory.CreateDirectory(Path.GetDirectoryName(p)); }
                catch (Exception ex)
                {
                    error = "Couldn't persist loaded skills (" + Bound(ex.Message, 200) + ") — reload the skill if it disappears.";
                    return false;
                }
                SweepStaleTmpOnce(p);
                string tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    JArray arr = new JArray();
                    foreach (string n in cur) { try { arr.Add(n); } catch { } }
                    File.WriteAllText(tmp, arr.ToString(Newtonsoft.Json.Formatting.None));
                    try
                    {
                        if (File.Exists(p)) File.Replace(tmp, p, null);
                        else File.Move(tmp, p);
                    }
                    catch
                    {
                        File.Copy(tmp, p, true);
                        try { File.Delete(tmp); } catch { }
                    }
                }
                catch (Exception ex)
                {
                    try { File.Delete(tmp); } catch { }
                    error = "Couldn't persist loaded skills (" + Bound(ex.Message, 200) + ") — reload the skill if it disappears.";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Couldn't persist loaded skills (" + Bound(ex.Message, 200) + ") — reload the skill if it disappears.";
                return false;
            }
        }

        private static string GetString(JObject o, params string[] keys)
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
