using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    public static class ForgePlans
    {
        private class PlanRecord
        {
            public string Sid = "";
            public string Id = "";
            public string Title = "";
            public List<string> Steps = new List<string>();
            public List<string> Risks = new List<string>();
            public string Status = "pending";
            public string Note = "";
            public TaskCompletionSource<string> Gate;
        }

        private static readonly object Sync = new object();
        private static readonly Dictionary<string, PlanRecord> Pending = new Dictionary<string, PlanRecord>(StringComparer.Ordinal);
        private static readonly Dictionary<string, PlanRecord> Last = new Dictionary<string, PlanRecord>(StringComparer.Ordinal);

        public static string SafeSid(string sid)
        {
            try { return McpBuild.SafeSid(sid); }
            catch { return "default"; }
        }

        private static string AgentDir()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "agent");
            try { Directory.CreateDirectory(d); } catch { }
            return d;
        }

        private static string PlanPath(string sid)
        {
            try { return Path.Combine(AgentDir(), SafeSid(sid) + ".plan.json"); }
            catch { return null; }
        }

        private static string Base36(long v)
        {
            const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";
            if (v <= 0) return "0";
            string r = "";
            while (v > 0) { r = digits[(int)(v % 36)] + r; v = v / 36; }
            return r;
        }

        private static string NewId()
        {
            string b = "";
            try { b = Base36(DateTime.UtcNow.Ticks); } catch { b = "0"; }
            string r = "";
            try { r = Guid.NewGuid().ToString("N").Substring(0, 4); } catch { r = "0000"; }
            return "p" + b + r;
        }

        private static JObject Snapshot(PlanRecord r)
        {
            JArray steps = new JArray();
            try { if (r.Steps != null) foreach (string s in r.Steps) steps.Add(s ?? ""); } catch { }
            JArray risks = new JArray();
            try { if (r.Risks != null) foreach (string s in r.Risks) risks.Add(s ?? ""); } catch { }
            return new JObject
            {
                ["type"] = "plan",
                ["sid"] = r.Sid ?? "",
                ["id"] = r.Id ?? "",
                ["title"] = r.Title ?? "",
                ["steps"] = steps,
                ["risks"] = risks,
                ["status"] = r.Status ?? "pending",
                ["note"] = r.Note ?? ""
            };
        }

        private static int SweptStaleTmps = 0;

        private static void SweepStaleTmps()
        {
            try
            {
                if (System.Threading.Interlocked.Exchange(ref SweptStaleTmps, 1) != 0) return;
                string dir = null;
                try { dir = AgentDir(); } catch { return; }
                if (string.IsNullOrEmpty(dir)) return;
                string[] files = null;
                try { files = Directory.GetFiles(dir, "*.plan.json.*.tmp"); } catch { return; }
                if (files == null) return;
                DateTime cut = DateTime.UtcNow - TimeSpan.FromHours(24);
                int n = 0;
                for (int i = 0; i < files.Length; i++)
                {
                    if (n >= 100) break;
                    string f = null;
                    try { f = files[i]; } catch { continue; }
                    if (string.IsNullOrEmpty(f)) continue;
                    try
                    {
                        DateTime w = File.GetLastWriteTimeUtc(f);
                        if (w > cut) continue;
                    }
                    catch { continue; }
                    try { File.Delete(f); n++; } catch { }
                }
            }
            catch { }
        }

        private static string SaveLast(string key, JObject payload)
        {
            try { SweepStaleTmps(); } catch { }
            string tmp = null;
            try
            {
                string p = PlanPath(key);
                if (p == null || payload == null) return "invalid plan path or payload";
                tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(tmp, payload.ToString(Newtonsoft.Json.Formatting.None));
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
                    try { if (tmp != null) File.Delete(tmp); } catch { }
                    return ex.Message;
                }
            }
            catch (Exception ex)
            {
                try { if (tmp != null) File.Delete(tmp); } catch { }
                return ex.Message;
            }
            return null;
        }

        private static JObject LoadLastFile(string key)
        {
            try
            {
                string p = PlanPath(key);
                if (p == null || !File.Exists(p)) return null;
                JObject o = JObject.Parse(File.ReadAllText(p));
                if (o == null) return null;
                return o;
            }
            catch { return null; }
        }

        private static void Emit(JObject payload)
        {
            try
            {
                Action<JObject> sender = McpBuild.CardSender;
                if (sender == null) return;
                try { sender(payload); } catch { }
            }
            catch { }
        }

        public static JObject CreatePending(string sid, string title, List<string> steps, List<string> risks)
        {
            string key = SafeSid(sid);
            TaskCompletionSource<string> orphan = null;
            PlanRecord rec = new PlanRecord();
            rec.Sid = key;
            rec.Id = NewId();
            rec.Title = (title ?? "").Trim();
            if (rec.Title.Length > 200) rec.Title = rec.Title.Substring(0, 200);
            rec.Steps = new List<string>();
            try
            {
                if (steps != null)
                    foreach (string s in steps)
                    {
                        if (rec.Steps.Count >= 30) break;
                        string t = (s ?? "").Trim();
                        if (t.Length == 0) continue;
                        if (t.Length > 240) t = t.Substring(0, 240);
                        rec.Steps.Add(t);
                    }
            }
            catch { }
            rec.Risks = new List<string>();
            try
            {
                if (risks != null)
                    foreach (string s in risks)
                    {
                        if (rec.Risks.Count >= 30) break;
                        string t = (s ?? "").Trim();
                        if (t.Length == 0) continue;
                        if (t.Length > 240) t = t.Substring(0, 240);
                        rec.Risks.Add(t);
                    }
            }
            catch { }
            rec.Status = "pending";
            rec.Note = "";
            rec.Gate = new TaskCompletionSource<string>();
            JObject payload;
            lock (Sync)
            {
                PlanRecord old = null;
                try { Pending.TryGetValue(key, out old); } catch { old = null; }
                if (old != null)
                {
                    try { orphan = old.Gate; } catch { orphan = null; }
                }
                try { Pending[key] = rec; } catch { }
                payload = Snapshot(rec);
            }
            if (orphan != null)
            {
                try { orphan.TrySetResult("revise:superseded by a newer plan"); } catch { }
            }
            return payload;
        }

        public static Task<string> DecisionTask(string sid, string id)
        {
            try
            {
                string key = SafeSid(sid);
                string want = (id ?? "").Trim();
                lock (Sync)
                {
                    PlanRecord rec = null;
                    try { Pending.TryGetValue(key, out rec); } catch { rec = null; }
                    if (rec == null) return null;
                    if (!string.Equals(rec.Id, want, StringComparison.Ordinal)) return null;
                    return rec.Gate.Task;
                }
            }
            catch { return null; }
        }

        public static bool SetTimeout(string sid, string id)
        {
            string key = SafeSid(sid);
            string want = (id ?? "").Trim();
            PlanRecord done = null;
            JObject payload = null;
            TaskCompletionSource<string> gate = null;
            lock (Sync)
            {
                PlanRecord rec = null;
                try { Pending.TryGetValue(key, out rec); } catch { rec = null; }
                if (rec == null) return false;
                if (!string.Equals(rec.Id, want, StringComparison.Ordinal)) return false;
                rec.Status = "timeout";
                try { Last[key] = rec; } catch { }
                try { Pending.Remove(key); } catch { }
                try { gate = rec.Gate; } catch { gate = null; }
                done = rec;
                try { payload = Snapshot(rec); } catch { payload = null; }
            }
            string saveErr = null;
            try { saveErr = SaveLast(key, payload); } catch (Exception ex) { saveErr = ex.Message; }
            if (gate != null)
            {
                try { gate.TrySetResult("timeout:"); } catch { }
            }
            if (payload != null)
            {
                try { Emit(payload); } catch { }
            }
            if (saveErr != null) return false;
            return done != null;
        }

        public static bool CancelPending(string sid, string id)
        {
            string key = SafeSid(sid);
            string want = (id ?? "").Trim();
            if (want.Length == 0) return false;
            PlanRecord done = null;
            JObject payload = null;
            TaskCompletionSource<string> gate = null;
            lock (Sync)
            {
                PlanRecord rec = null;
                try { Pending.TryGetValue(key, out rec); } catch { rec = null; }
                if (rec == null) return false;
                if (!string.Equals(rec.Id, want, StringComparison.Ordinal)) return false;
                rec.Status = "cancelled";
                try { Last[key] = rec; } catch { }
                try { Pending.Remove(key); } catch { }
                try { gate = rec.Gate; } catch { gate = null; }
                done = rec;
                try { payload = Snapshot(rec); } catch { payload = null; }
            }
            string saveErr2 = null;
            try { saveErr2 = SaveLast(key, payload); } catch (Exception ex) { saveErr2 = ex.Message; }
            if (gate != null)
            {
                try { gate.TrySetResult("cancelled:"); } catch { }
            }
            if (payload != null)
            {
                try { Emit(payload); } catch { }
            }
            if (saveErr2 != null) return false;
            return done != null;
        }

        public static string ResolvePlan(string sid, string planId, string decision, string note)
        {
            try
            {
                string d = (decision ?? "").Trim().ToLowerInvariant();
                if (d != "approve" && d != "reject" && d != "revise") return "Unknown plan decision — use approve, reject, or revise.";
                string n = (note ?? "").Trim();
                if (n.Length > 500) n = n.Substring(0, 500);
                string key = SafeSid(sid);
                string want = (planId ?? "").Trim();
                if (want.Length == 0) return "Missing plan id — no pending plan to decide.";
                PlanRecord done = null;
                JObject payload = null;
                TaskCompletionSource<string> gate = null;
                lock (Sync)
                {
                    PlanRecord rec = null;
                    try { Pending.TryGetValue(key, out rec); } catch { rec = null; }
                    if (rec == null) return "No pending plan '" + want + "' — it may already be decided or timed out.";
                    if (!string.Equals(rec.Id, want, StringComparison.Ordinal)) return "No pending plan '" + want + "' — it may already be decided or timed out.";
                    rec.Status = d == "approve" ? "approved" : (d == "reject" ? "rejected" : "revised");
                    rec.Note = n;
                    try { Last[key] = rec; } catch { }
                    try { Pending.Remove(key); } catch { }
                    try { gate = rec.Gate; } catch { gate = null; }
                    done = rec;
                    try { payload = Snapshot(rec); } catch { payload = null; }
                }
                string saveErr3 = null;
                try { saveErr3 = SaveLast(key, payload); } catch (Exception ex) { saveErr3 = ex.Message; }
                if (gate != null)
                {
                    try { gate.TrySetResult(d + ":" + n); } catch { }
                }
                if (payload != null)
                {
                    try { Emit(payload); } catch { }
                }
                if (saveErr3 != null) return "Plan '" + want + "' decided but not persisted (" + saveErr3 + ").";
                if (done == null) return "No pending plan '" + want + "' — it may already be decided or timed out.";
                return null;
            }
            catch (Exception ex) { return "Couldn't record the plan decision (" + ex.Message + ")."; }
        }

        public static void Evict(string sid)
        {
            try
            {
                string key = SafeSid(sid);
                lock (Sync)
                {
                    try { Pending.Remove(key); } catch { }
                    try { Last.Remove(key); } catch { }
                }
            }
            catch { }
        }

        public static JObject PendingPlan(string sid)
        {
            try
            {
                string key = SafeSid(sid);
                lock (Sync)
                {
                    PlanRecord rec = null;
                    try { Pending.TryGetValue(key, out rec); } catch { rec = null; }
                    if (rec == null) return null;
                    try { return Snapshot(rec); } catch { return null; }
                }
            }
            catch { return null; }
        }

        public static JObject LastPlan(string sid)
        {
            try
            {
                string key = SafeSid(sid);
                lock (Sync)
                {
                    PlanRecord rec = null;
                    try { Last.TryGetValue(key, out rec); } catch { rec = null; }
                    if (rec != null)
                    {
                        try { return Snapshot(rec); } catch { return null; }
                    }
                }
                JObject file = LoadLastFile(key);
                if (file == null) return null;
                try
                {
                    PlanRecord cached = new PlanRecord();
                    cached.Sid = key;
                    try { cached.Title = ((string)file["title"] ?? "").Trim(); if (cached.Title.Length > 200) cached.Title = cached.Title.Substring(0, 200); } catch { cached.Title = ""; }
                    try { cached.Id = (string)file["id"] ?? ""; } catch { cached.Id = ""; }
                    try
                    {
                        JArray arr = file["steps"] as JArray;
                        if (arr != null) foreach (JToken t in arr)
                        {
                            if (cached.Steps.Count >= 30) break;
                            try
                            {
                                string s = ((string)t ?? "").Trim();
                                if (s.Length == 0) continue;
                                if (s.Length > 240) s = s.Substring(0, 240);
                                cached.Steps.Add(s);
                            }
                            catch { }
                        }
                    }
                    catch { }
                    try
                    {
                        JArray arr = file["risks"] as JArray;
                        if (arr != null) foreach (JToken t in arr)
                        {
                            if (cached.Risks.Count >= 30) break;
                            try
                            {
                                string s = ((string)t ?? "").Trim();
                                if (s.Length == 0) continue;
                                if (s.Length > 240) s = s.Substring(0, 240);
                                cached.Risks.Add(s);
                            }
                            catch { }
                        }
                    }
                    catch { }
                    try { cached.Status = (string)file["status"] ?? ""; } catch { cached.Status = ""; }
                     if (cached.Status != "approved" && cached.Status != "rejected" && cached.Status != "revised" && cached.Status != "timeout" && cached.Status != "cancelled") cached.Status = "timeout";
                    try { cached.Note = ((string)file["note"] ?? "").Trim(); if (cached.Note.Length > 500) cached.Note = cached.Note.Substring(0, 500); } catch { cached.Note = ""; }
                    cached.Gate = null;
                    lock (Sync)
                    {
                        try { if (!Last.ContainsKey(key)) Last[key] = cached; } catch { }
                    }
                    try { return Snapshot(cached); } catch { return file; }
                }
                catch { }
                return file;
            }
            catch { return null; }
        }

        public static JObject Payload(string sid, string id)
        {
            try
            {
                string key = SafeSid(sid);
                string want = (id ?? "").Trim();
                if (want.Length == 0) return null;
                JObject pending = PendingPlan(key);
                try { if (pending != null && string.Equals((string)pending["id"], want, StringComparison.Ordinal)) return pending; } catch { }
                lock (Sync)
                {
                    PlanRecord rec = null;
                    try { Last.TryGetValue(key, out rec); } catch { rec = null; }
                    if (rec != null && string.Equals(rec.Id, want, StringComparison.Ordinal))
                    {
                        try { return Snapshot(rec); } catch { return null; }
                    }
                }
                JObject file = LoadLastFile(key);
                try { if (file != null && string.Equals((string)file["id"], want, StringComparison.Ordinal)) return file; } catch { }
                return null;
            }
            catch { return null; }
        }
    }
}
