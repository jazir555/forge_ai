using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    public static class ForgeCommands
    {
        public const int MaxFiles = 50;
        public const int MaxBodyChars = 8192;
        public const int MaxDescriptionChars = 160;
        public const int MaxArgumentHintChars = 120;
        public const int MaxModelChars = 200;

        private static readonly Regex NameRe = new Regex("^[a-z0-9][a-z0-9-_]{0,39}$", RegexOptions.Compiled);

        private static readonly HashSet<string> Reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "new", "clear", "compact", "summarize", "smol", "condense",
            "undo", "redo", "regen", "regenerate", "copy", "copy-session",
            "export", "model", "models", "provider", "connect", "mcps",
            "agents", "settings", "history", "sessions", "resume", "continue",
            "rename", "thinking", "toggle-thinking", "status", "review", "rules", "roots",
            "about", "help", "allow", "deny", "undeny", "auto-approve",
            "autoapprove", "approve-all", "approveall",             "unrevert", "diff",
            "timeline", "share", "init", "themes", "todos", "plan", "skills",
            "shortcuts", "keys", "tree", "tools"
        };

        private static readonly Dictionary<string, string> BuiltInDescriptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "new", "start a fresh chat · /clear" },
            { "clear", "start a fresh chat · alias of /new" },
            { "compact", "summarize older turns · /summarize /smol /condense" },
            { "summarize", "summarize older turns · alias of /compact" },
            { "smol", "summarize older turns · alias of /compact" },
            { "condense", "summarize older turns · alias of /compact" },
            { "undo", "revert the last turn" },
            { "redo", "restore the last reverted turn" },
            { "regen", "re-run the last prompt · /regenerate" },
            { "regenerate", "re-run the last prompt · alias of /regen" },
            { "copy", "copy the last answer · /copy-session copies all" },
            { "copy-session", "copy the whole chat · scope variant of /copy (all turns)" },
            { "export", "save the transcript as markdown" },
            { "model", "switch model · /models" },
            { "models", "switch model · alias of /model" },
            { "provider", "switch provider or open provider settings" },
            { "connect", "alias of /provider (opens settings when no slug)" },
            { "mcps", "MCP servers: list, enable, disable, start, stop, timeout" },
            { "agents", "list subagent roles" },
            { "settings", "open settings" },
            { "history", "search and restore chats · /sessions /resume · /continue resumes the interrupted turn (or opens history)" },
            { "sessions", "search and restore chats · alias of /history" },
            { "resume", "search and restore chats · alias of /history" },
            { "continue", "resume the interrupted turn · opens history when idle" },
            { "rename", "rename the current chat" },
            { "thinking", "show or hide thinking blocks · /toggle-thinking" },
            { "toggle-thinking", "show or hide thinking blocks · alias of /thinking" },
            { "status", "live context and usage" },
            { "review", "design review of the active model" },
            { "rules", "show always-loaded rules · manage in Settings → Rules" },
            { "roots", "list workspace roots shared with MCP servers" },
            { "about", "panel and provider info" },
            { "help", "list all commands" },
            { "allow", "always allow a tool" },
            { "deny", "block a tool · /undeny lifts it" },
            { "undeny", "unblock a tool · /deny blocks it" },
            { "auto-approve", "master switch · /autoapprove /approve-all" },
            { "autoapprove", "master switch · alias of /auto-approve" },
            { "approve-all", "master switch · alias of /auto-approve" },
            { "approveall", "master switch · alias of /auto-approve" },
            { "unrevert", "restore the last reverted turns" },
            { "diff", "show the change diff for this session" },
            { "timeline", "show the session event timeline" },
            { "share", "save this transcript locally (local-only export, no remote link service)" },
            { "init", "capture the current assembly context" },
            { "themes", "switch the dark / light palette" },
            { "todos", "show session tasks" },
            { "plan", "show the current plan · approve, revise or reject it" },
            { "skills", "list skills · manage in Settings → Skills" },
            { "tools", "browse tools by name · Settings → Tools" },
            { "shortcuts", "show keyboard shortcuts · /keys" },
            { "keys", "show keyboard shortcuts · /shortcuts" },
            { "tree", "show history as a tree · /history for the flat list" }
        };

        private sealed class PendingSave
        {
            public string Name;
            public string Description;
            public string ArgumentHint;
            public string Body;
            public string Model;
        }

        private sealed class CommandSnapshot
        {
            public string Name;
            public string Path;
            public string Body;
            public bool Existed;
        }

        private static string CommandsDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "commands"); }
        }

        public static JObject BuildPayload()
        {
            try
            {
                bool truncated = false;
                JArray custom = ReadCustomArray(out truncated);
                JObject payload = new JObject
                {
                    ["type"] = "commands",
                    ["custom"] = custom,
                    ["builtIn"] = BuiltInArray()
                };
                if (truncated)
                {
                    payload["truncated"] = true;
                    payload["status"] = "Some entries were truncated to caps on read; save again to persist the truncated form.";
                }
                return payload;
            }
            catch
            {
                try
                {
                    return new JObject
                    {
                        ["type"] = "commands",
                        ["custom"] = new JArray(),
                        ["builtIn"] = BuiltInArray()
                    };
                }
                catch
                {
                    return new JObject { ["type"] = "commands" };
                }
            }
        }

        public static string TrySave(JToken commandsToken, out JObject payload)
        {
            payload = null;
            try
            {
                if (commandsToken == null || commandsToken.Type == JTokenType.Null || commandsToken.Type == JTokenType.Undefined)
                    return "Custom commands must be sent as an array — nothing saved.";
                JArray arr = commandsToken as JArray;
                if (arr == null)
                    return "Custom commands must be sent as an array — nothing saved.";
                List<PendingSave> pendings = new List<PendingSave>();
                List<string> deletes = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int index = 0;
                foreach (JToken item in arr)
                {
                    index++;
                    JObject o = item as JObject;
                    if (o == null)
                        return "Custom command #" + index + " must be an object with a name — nothing saved.";
                    bool isDelete = GetDeleteFlag(o);
                    string rawName = GetFirstString(o, "name");
                    string name = NormalizeName(rawName);
                    if (string.IsNullOrEmpty(name))
                    {
                        string shown = (rawName ?? "").Trim();
                        if (shown.Length == 0)
                            return "Custom command #" + index + " needs a name (a-z, 0-9, - or _, up to 40 chars) — nothing saved.";
                        return "Custom command '/" + Bound(shown, 60) + "' must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars) — nothing saved.";
                    }
                    if (!NameRe.IsMatch(name))
                        return "Custom command '/" + name + "' must match ^[a-z0-9][a-z0-9-_]{0,39}$ (lowercase, up to 40 chars) — nothing saved.";
                    if (Reserved.Contains(name))
                        return "'/" + name + "' is a built-in command — pick another name — nothing saved.";
                    if (!seen.Add(name))
                        return "Duplicate custom command '/" + name + "' — names are case-insensitive and must be unique. Nothing saved.";
                    if (isDelete)
                    {
                        deletes.Add(name);
                        continue;
                    }
                    string desc = GetFirstString(o, "description") ?? "";
                    string hint = GetFirstString(o, "argumentHint", "argument-hint", "argument_hint", "argumenthint") ?? "";
                    string body = GetFirstString(o, "body", "prompt") ?? "";
                    string model = GetFirstString(o, "model") ?? "";
                    desc = desc.Trim();
                    hint = hint.Trim();
                    model = model.Trim();
                    if (desc.Length > MaxDescriptionChars)
                        return "Custom command '/" + name + "' description is too long (" + desc.Length + " chars, cap is 160) — shorten it, then save again.";
                    if (hint.Length > MaxArgumentHintChars)
                        return "Custom command '/" + name + "' argument hint is too long (" + hint.Length + " chars, cap is 120) — shorten it, then save again.";
                    if (model.Length > MaxModelChars)
                        return "Custom command '/" + name + "' model is too long (" + model.Length + " chars, cap is 200) — shorten it, then save again.";
                    if (body.Length > MaxBodyChars)
                        return "Custom command '/" + name + "' body is too long (" + body.Length + " chars, cap is 8192) — shorten it, then save again.";
                    if (ContainsNewline(desc))
                        return "Custom command '/" + name + "' description must be a single line — nothing saved.";
                    if (ContainsNewline(hint))
                        return "Custom command '/" + name + "' argument hint must be a single line — nothing saved.";
                    if (ContainsNewline(model))
                        return "Custom command '/" + name + "' model must be a single line — nothing saved.";
                    pendings.Add(new PendingSave { Name = name, Description = desc, ArgumentHint = hint, Body = body, Model = model });
                }
                HashSet<string> existing = ListExistingNames();
                HashSet<string> finalSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string e in existing)
                {
                    bool removed = false;
                    foreach (string d in deletes)
                    {
                        if (string.Equals(e, d, StringComparison.OrdinalIgnoreCase)) { removed = true; break; }
                    }
                    if (!removed) finalSet.Add(e);
                }
                foreach (PendingSave p in pendings) finalSet.Add(p.Name);
                if (finalSet.Count > MaxFiles)
                    return "Too many custom commands (" + finalSet.Count + ", cap is 50) — remove some, then save again.";
                bool commandsDirExisted = false;
                try { commandsDirExisted = Directory.Exists(CommandsDir); } catch { commandsDirExisted = false; }
                try
                {
                    Directory.CreateDirectory(CommandsDir);
                }
                catch (Exception ex)
                {
                    return "Couldn't save custom commands (" + Bound(ex.Message, 200) + ") — try again.";
                }
                Dictionary<string, CommandSnapshot> snapshots = new Dictionary<string, CommandSnapshot>(StringComparer.OrdinalIgnoreCase);
                string snapshotError = null;
                try
                {
                    HashSet<string> affected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string d in deletes) affected.Add(d);
                    foreach (PendingSave p in pendings) affected.Add(p.Name);
                    foreach (string name in affected)
                    {
                        string found = FindCommandFile(CommandsDir, name);
                        if (found != null)
                        {
                            string body;
                            try { body = File.ReadAllText(found); }
                            catch (Exception ex) { snapshotError = "Couldn't save custom commands (" + Bound(ex.Message, 200) + ") — try again."; break; }
                            snapshots[name] = new CommandSnapshot { Name = name, Path = found, Body = body, Existed = true };
                        }
                        else
                        {
                            snapshots[name] = new CommandSnapshot { Name = name, Path = Path.Combine(CommandsDir, name + ".md"), Body = null, Existed = false };
                        }
                    }
                }
                catch (Exception ex) { snapshotError = "Couldn't save custom commands (" + Bound(ex.Message, 200) + ") — try again."; }
                if (snapshotError != null)
                {
                    payload = BuildPayload();
                    return snapshotError;
                }
                try
                {
                    foreach (string d in deletes) DeleteCommandFile(d);
                    foreach (PendingSave p in pendings) WriteCommandFileAtomic(p);
                }
                catch (Exception ex)
                {
                    try { RollbackCommandWrites(CommandsDir, snapshots, commandsDirExisted); } catch { }
                    return "Couldn't save custom commands (" + Bound(ex.Message, 200) + ") — try again.";
                }
                payload = BuildPayload();
                return null;
            }
            catch (Exception ex)
            {
                payload = null;
                return "Couldn't save custom commands (" + Bound(ex.Message, 200) + ") — try again.";
            }
        }

        private static JArray BuiltInArray()
        {
            List<string> names = new List<string>(BuiltInDescriptions.Keys);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            JArray arr = new JArray();
            foreach (string n in names)
            {
                string d = BuiltInDescriptions[n] ?? "";
                arr.Add(new JObject { ["name"] = n, ["description"] = d });
            }
            return arr;
        }

        private static JArray ReadCustomArray(out bool truncated)
        {
            truncated = false;
            JArray arr = new JArray();
            try
            {
                string dir = CommandsDir;
                if (!Directory.Exists(dir)) return arr;
                string[] files;
                try { files = Directory.GetFiles(dir, "*.md"); }
                catch { return arr; }
                List<Tuple<string, JObject>> rows = new List<Tuple<string, JObject>>();
                foreach (string f in files)
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(f) ?? "";
                        string norm = NormalizeName(baseName);
                        if (string.IsNullOrEmpty(norm) || !NameRe.IsMatch(norm)) continue;
                        if (Reserved.Contains(norm)) continue;
                        string text = File.ReadAllText(f);
                        string desc, hint, model, body;
                        ParseFileText(text, out desc, out hint, out model, out body);
                        if (desc.Length > MaxDescriptionChars) { desc = desc.Substring(0, MaxDescriptionChars); truncated = true; }
                        if (hint.Length > MaxArgumentHintChars) { hint = hint.Substring(0, MaxArgumentHintChars); truncated = true; }
                        if (model.Length > MaxModelChars) { model = model.Substring(0, MaxModelChars); truncated = true; }
                        if (body.Length > MaxBodyChars) { body = body.Substring(0, MaxBodyChars); truncated = true; }
                        JObject o = new JObject
                        {
                            ["name"] = norm,
                            ["description"] = desc,
                            ["argumentHint"] = hint,
                            ["body"] = body,
                            ["model"] = model
                        };
                        rows.Add(Tuple.Create(norm, o));
                    }
                    catch { }
                }
                rows.Sort((a, b) => StringComparer.OrdinalIgnoreCase.Compare(a.Item1, b.Item1));
                foreach (Tuple<string, JObject> r in rows) arr.Add(r.Item2);
            }
            catch { }
            return arr;
        }

        private static HashSet<string> ListExistingNames()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string dir = CommandsDir;
                if (!Directory.Exists(dir)) return set;
                string[] files;
                try { files = Directory.GetFiles(dir, "*.md"); }
                catch { return set; }
                foreach (string f in files)
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(f) ?? "";
                        string norm = NormalizeName(baseName);
                        if (!string.IsNullOrEmpty(norm) && NameRe.IsMatch(norm) && !Reserved.Contains(norm))
                            set.Add(norm);
                    }
                    catch { }
                }
            }
            catch { }
            return set;
        }

        private static void DeleteCommandFile(string name)
        {
            string dir = CommandsDir;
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

        private static string FindCommandFile(string dir, string name)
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

        private static void RollbackCommandWrites(string dir, Dictionary<string, CommandSnapshot> snapshots, bool dirExisted)
        {
            try
            {
                if (snapshots != null)
                {
                    foreach (KeyValuePair<string, CommandSnapshot> kv in snapshots)
                    {
                        try
                        {
                            CommandSnapshot s = kv.Value;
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
                                    string cur = FindCommandFile(dir, kv.Key);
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

        private static void WriteCommandFileAtomic(PendingSave p)
        {
            string dir = CommandsDir;
            string dest = Path.Combine(dir, p.Name + ".md");
            string text = SerializeFileText(p.Description, p.ArgumentHint, p.Model, p.Body);
            SweepStaleTmpOnce(dest);
            string tmp = dest + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, text);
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

        private static string SerializeFileText(string description, string hint, string model, string body)
        {
            string d = description ?? "";
            string h = hint ?? "";
            string m = model ?? "";
            string b = body ?? "";
            b = b.Replace("\r\n", "\n").Replace("\r", "\n");
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            sb.Append("---\n");
            sb.Append("description: ").Append(QuoteYamlValue(d)).Append("\n");
            sb.Append("argument-hint: ").Append(QuoteYamlValue(h)).Append("\n");
            if (!string.IsNullOrWhiteSpace(m)) sb.Append("model: ").Append(QuoteYamlValue(m.Trim())).Append("\n");
            sb.Append("---\n");
            sb.Append("\n");
            sb.Append(b);
            if (!b.EndsWith("\n")) sb.Append("\n");
            return sb.ToString();
        }

        private static void ParseFileText(string text, out string description, out string hint, out string model, out string body)
        {
            description = "";
            hint = "";
            model = "";
            body = "";
            try
            {
                if (text == null) text = "";
                string norm = text.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] lines = norm.Split('\n');
                int first = 0;
                while (first < lines.Length && lines[first].Trim().Length == 0) first++;
                if (first >= lines.Length || lines[first].Trim() != "---")
                {
                    body = text;
                    return;
                }
                int second = -1;
                for (int i = first + 1; i < lines.Length; i++)
                {
                    if (lines[i].Trim() == "---") { second = i; break; }
                }
                if (second < 0)
                {
                    body = text;
                    return;
                }
                for (int i = first + 1; i < second; i++)
                {
                    try
                    {
                        string line = lines[i];
                        int colon = line.IndexOf(':');
                        if (colon < 0) continue;
                        string key = line.Substring(0, colon).Trim().ToLowerInvariant();
                        string value = line.Substring(colon + 1).Trim();
                        value = Unquote(value);
                        if (key == "description") description = value;
                        else if (key == "argument-hint" || key == "argument_hint" || key == "argumenthint" || key == "argumentHint") hint = value;
                        else if (key == "model") model = value;
                    }
                    catch { }
                }
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                for (int i = second + 1; i < lines.Length; i++)
                {
                    if (i > second + 1) sb.Append("\n");
                    sb.Append(lines[i]);
                }
                string raw = sb.ToString();
                while (raw.StartsWith("\n")) raw = raw.Substring(1);
                body = raw.Replace("\n", Environment.NewLine);
            }
            catch
            {
                description = "";
                hint = "";
                model = "";
                body = text ?? "";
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
                    System.Text.StringBuilder sb = new System.Text.StringBuilder(inner.Length);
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

        private static bool ContainsNewline(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return false;
                return s.IndexOf('\r') >= 0 || s.IndexOf('\n') >= 0;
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
