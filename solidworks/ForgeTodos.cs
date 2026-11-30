using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    public static class ForgeTodos
    {
        public const int MaxTodos = 50;
        public const int MaxContentChars = 240;

        private static readonly Regex IdRe = new Regex("^[A-Za-z0-9_-]{1,64}$", RegexOptions.Compiled);

        private static readonly HashSet<string> ValidStatuses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "pending", "in_progress", "completed", "cancelled"
        };

        private static readonly HashSet<string> ValidPriorities = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "high", "medium", "low"
        };

        private static string TodosDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "agent"); }
        }

        private static string TodosPath(string sid)
        {
            try { return Path.Combine(TodosDir, SafeSid(sid) + ".todos.json"); }
            catch { return null; }
        }

        public static string SafeSid(string sid)
        {
            try
            {
                string s = (sid ?? "").Trim();
                if (s.Length == 0) return "nosid";
                try { s = Path.GetFileName(s); } catch { }
                if (string.IsNullOrEmpty(s)) return "nosid";
                foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c.ToString(), "_");
                s = s.Trim();
                if (s.Length == 0 || s == "." || s == "..") return "nosid";
                if (s.Length > 128) s = s.Substring(0, 128);
                s = s.Trim();
                if (s.Length == 0 || s == "." || s == "..") return "nosid";
                return s;
            }
            catch { return "nosid"; }
        }

        public static JArray Load(string sid)
        {
            try
            {
                string p = TodosPath(sid);
                try
                {
                    if (string.IsNullOrEmpty(p) || !File.Exists(p))
                    {
                        string safe = null;
                        try { safe = SafeSid(sid); } catch { safe = "nosid"; }
                        if (string.Equals(safe, "nosid", StringComparison.OrdinalIgnoreCase))
                        {
                            string alt = null;
                            try { alt = Path.Combine(TodosDir, "default.todos.json"); } catch { alt = null; }
                            if (!string.IsNullOrEmpty(alt) && !string.Equals(alt, p, StringComparison.OrdinalIgnoreCase) && File.Exists(alt)) p = alt;
                            else return new JArray();
                        }
                        else return new JArray();
                    }
                }
                catch { return new JArray(); }
                JArray arr = null;
                try { arr = JArray.Parse(File.ReadAllText(p)); }
                catch { return new JArray(); }
                if (arr == null) return new JArray();
                JArray out_ = new JArray();
                foreach (JToken t in arr)
                {
                    try
                    {
                        JObject o = t as JObject;
                        if (o == null) continue;
                        string id = GetString(o, "id");
                        string content = GetString(o, "content");
                        if (string.IsNullOrEmpty(id) || !IdRe.IsMatch(id.Trim())) continue;
                        if (string.IsNullOrEmpty(content) || content.Trim().Length == 0) continue;
                        if (content.Length > MaxContentChars) content = content.Substring(0, MaxContentChars);
                        out_.Add(new JObject
                        {
                            ["id"] = id.Trim(),
                            ["content"] = content,
                            ["status"] = NormalizeStatus(GetString(o, "status"), "pending"),
                            ["priority"] = NormalizePriority(GetString(o, "priority"), "medium")
                        });
                    }
                    catch { }
                }
                return out_;
            }
            catch { return new JArray(); }
        }

        public static JArray Replace(string sid, JToken todos, out string error)
        {
            error = null;
            try
            {
                if (todos == null || todos.Type == JTokenType.Null || todos.Type == JTokenType.Undefined)
                {
                    error = "Todos must be sent as an array — nothing saved.";
                    return Load(sid);
                }
                JArray arr = todos as JArray;
                if (arr == null)
                {
                    error = "Todos must be sent as an array — nothing saved.";
                    return Load(sid);
                }
                if (arr.Count > MaxTodos)
                {
                    error = "Too many todos (" + arr.Count + ", cap is 50) — remove some, then save again.";
                    return Load(sid);
                }
                JArray norm = new JArray();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                int index = 0;
                foreach (JToken item in arr)
                {
                    index++;
                    JObject o = item as JObject;
                    if (o == null)
                    {
                        error = "Todo #" + index + " must be an object with content — nothing saved.";
                        return Load(sid);
                    }
                    string rawId = GetString(o, "id");
                    string trimmedId = (rawId ?? "").Trim();
                    string id = trimmedId.Length == 0 ? ("t" + index) : trimmedId;
                    if (!IdRe.IsMatch(id))
                    {
                        error = "Todo #" + index + " id '" + Bound(rawId ?? "", 64) + "' must match ^[A-Za-z0-9_-]{1,64}$ — nothing saved.";
                        return Load(sid);
                    }
                    if (!seen.Add(id))
                    {
                        error = "Duplicate todo id '" + id + "' — ids are case-insensitive and must be unique. Nothing saved.";
                        return Load(sid);
                    }
                    string content = GetString(o, "content");
                    if (content != null) content = content.Trim();
                    if (string.IsNullOrEmpty(content))
                    {
                        error = "Todo #" + index + " ('" + id + "') needs content (1–240 chars) — nothing saved.";
                        return Load(sid);
                    }
                    if (content.Length > MaxContentChars)
                    {
                        error = "Todo '" + id + "' content is too long (" + content.Length + " chars, cap is 240) — shorten it, then save again.";
                        return Load(sid);
                    }
                    string rawStatus = GetString(o, "status");
                    string status = string.IsNullOrEmpty(rawStatus) ? "pending" : rawStatus.Trim().ToLowerInvariant();
                    if (!ValidStatuses.Contains(status))
                    {
                        error = "Todo '" + id + "' status '" + Bound(rawStatus ?? "", 32) + "' must be one of pending|in_progress|completed|cancelled — nothing saved.";
                        return Load(sid);
                    }
                    string rawPriority = GetString(o, "priority");
                    string priority = string.IsNullOrEmpty(rawPriority) ? "medium" : rawPriority.Trim().ToLowerInvariant();
                    if (!ValidPriorities.Contains(priority))
                    {
                        error = "Todo '" + id + "' priority '" + Bound(rawPriority ?? "", 32) + "' must be one of high|medium|low — nothing saved.";
                        return Load(sid);
                    }
                    norm.Add(new JObject { ["id"] = id, ["content"] = content, ["status"] = status, ["priority"] = priority });
                }
                string writeError = WriteArray(sid, norm);
                if (writeError != null)
                {
                    error = writeError;
                    return Load(sid);
                }
                error = null;
                return norm;
            }
            catch (Exception ex)
            {
                error = "Couldn't save todos (" + Bound(ex.Message, 200) + ") — try again.";
                try { return Load(sid); }
                catch { return new JArray(); }
            }
        }

        public static JArray Toggle(string sid, string id, out string error)
        {
            error = null;
            try
            {
                string want = (id ?? "").Trim();
                if (want.Length == 0)
                {
                    error = "Todo id is required — nothing changed.";
                    return Load(sid);
                }
                JArray arr = Load(sid);
                int found = -1;
                for (int i = 0; i < arr.Count; i++)
                {
                    try
                    {
                        JObject o = arr[i] as JObject;
                        if (o == null) continue;
                        string cur = (string)o["id"];
                        if (string.Equals(cur, want, StringComparison.OrdinalIgnoreCase)) { found = i; break; }
                    }
                    catch { }
                }
                if (found < 0)
                {
                    error = "Unknown todo id '" + Bound(want, 64) + "' — nothing changed.";
                    return arr;
                }
                try
                {
                    JObject o = (JObject)arr[found];
                    string cur = NormalizeStatus(GetString(o, "status"), "pending");
                    if (string.Equals(cur, "completed", StringComparison.OrdinalIgnoreCase)) o["status"] = "pending";
                    else if (string.Equals(cur, "cancelled", StringComparison.OrdinalIgnoreCase)) o["status"] = "cancelled";
                    else o["status"] = "completed";
                }
                catch (Exception ex)
                {
                    error = "Couldn't toggle todo (" + Bound(ex.Message, 200) + ") — try again.";
                    return Load(sid);
                }
                string writeError = WriteArray(sid, arr);
                if (writeError != null)
                {
                    error = writeError;
                    return Load(sid);
                }
                error = null;
                return arr;
            }
            catch (Exception ex)
            {
                error = "Couldn't toggle todo (" + Bound(ex.Message, 200) + ") — try again.";
                try { return Load(sid); }
                catch { return new JArray(); }
            }
        }

        public static JObject Payload(string sid)
        {
            try { return new JObject { ["type"] = "todos", ["sid"] = SafeSid(sid), ["todos"] = Load(sid) }; }
            catch
            {
                try { return new JObject { ["type"] = "todos", ["sid"] = "nosid", ["todos"] = new JArray() }; }
                catch { return new JObject(); }
            }
        }

        private static string WriteArray(string sid, JArray arr)
        {
            try
            {
                string p = TodosPath(sid);
                if (string.IsNullOrEmpty(p)) return "Couldn't save todos (bad session id) — try again.";
                try { Directory.CreateDirectory(Path.GetDirectoryName(p)); }
                catch (Exception ex) { return "Couldn't save todos (" + Bound(ex.Message, 200) + ") — try again."; }
                string tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(tmp, arr.ToString(Newtonsoft.Json.Formatting.None));
                    if (File.Exists(p)) File.Replace(tmp, p, null);
                    else File.Move(tmp, p);
                }
                catch (Exception ex)
                {
                    try { File.Delete(tmp); } catch { }
                    return "Couldn't save todos (" + Bound(ex.Message, 200) + ") — try again.";
                }
                return null;
            }
            catch (Exception ex) { return "Couldn't save todos (" + Bound(ex.Message, 200) + ") — try again."; }
        }

        private static string NormalizeStatus(string v, string fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(v)) return fallback;
                string t = v.Trim().ToLowerInvariant();
                if (ValidStatuses.Contains(t)) return t;
            }
            catch { }
            return fallback;
        }

        private static string NormalizePriority(string v, string fallback)
        {
            try
            {
                if (string.IsNullOrEmpty(v)) return fallback;
                string t = v.Trim().ToLowerInvariant();
                if (ValidPriorities.Contains(t)) return t;
            }
            catch { }
            return fallback;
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
                        if (t.Type == JTokenType.String) return (string)t;
                        if (t.Type == JTokenType.Integer || t.Type == JTokenType.Float || t.Type == JTokenType.Boolean)
                            return t.ToString();
                    }
                    catch { }
                }
            }
            catch { }
            return null;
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
