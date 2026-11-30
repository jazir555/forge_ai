using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    /// <summary>
    /// Dev-mode OBSERVABILITY (panel-testing.md). When enabled it logs EVERYTHING the panel does — every inbound
    /// user message, the intent internals (raw text, parsed action, confidence, ambiguities, routed handler,
    /// acted-vs-asked), and every rendered outbound message — to a JSONL file so we + the test-loop can see every
    /// teeny-tiny detail of a human-like session and build the failure corpus.
    ///
    /// It grants NO powers: it is read-only logging of the SAME UI a person drives, off by default, and never
    /// touches the model. Enable with the env var FORGE_PANEL_CAPTURE=1 (or drop a file %TEMP%\forge-capture\ON).
    /// Best-effort throughout — a logging failure never disturbs the panel.
    /// </summary>
    public static class PanelCapture
    {
        private static readonly object Gate = new object();
        private static bool? _enabled;
        private static string _file;
        private static string _stamp;
        private static int _part;
        private const long MaxBytes = 52428800;

        public static bool Enabled
        {
            get
            {
                if (_enabled.HasValue) return _enabled.Value;
                bool on = false;
                try
                {
                    string env = Environment.GetEnvironmentVariable("FORGE_PANEL_CAPTURE");
                    on = env == "1" || string.Equals(env, "true", StringComparison.OrdinalIgnoreCase);
                    if (!on) on = File.Exists(Path.Combine(Dir(), "ON"));   // file flag = easy toggle without restart
                }
                catch { }
                _enabled = on;
                return on;
            }
        }

        // Re-read the flag (the file toggle can change mid-session without a restart).
        public static void Refresh() { _enabled = null; }

        private static string Dir()
        {
            string d = Path.Combine(Path.GetTempPath(), "forge-capture");
            try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
            return d;
        }

        private static string File_()
        {
            if (_file != null) return _file;
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            _stamp = stamp;
            _part = 1;
            _file = Path.Combine(Dir(), "panel-" + stamp + ".jsonl");
            return _file;
        }

        private static void RotateIfNeeded()
        {
            try
            {
                if (_file == null || _stamp == null) return;
                FileInfo fi = new FileInfo(_file);
                if (!fi.Exists || fi.Length < MaxBytes) return;
                _part++;
                string name = "panel-" + _stamp + "-" + _part.ToString() + ".jsonl";
                _file = Path.Combine(Dir(), name);
            }
            catch { }
        }

        // kind: "in" (user msg) | "parse" (intent internals) | "out" (rendered panel msg) | "note"
        public static void Log(string kind, object payload)
        {
            if (!Enabled) return;
            try
            {
                // API keys must never land in the capture log even under this opt-in dev flag:
                // scrub any "key" field recursively before serializing (saveKey/fetchModels carry raw keys).
                var row = new
                {
                    ts = DateTime.UtcNow.ToString("o"),
                    kind,
                    data = ScrubSecrets(payload)
                };
                string line = JsonConvert.SerializeObject(row);
                lock (Gate)
                {
                    string f = File_();
                    RotateIfNeeded();
                    f = _file;
                    File.AppendAllText(f, line + Environment.NewLine);
                }
            }
            catch { /* observability is best-effort — never disturb the panel */ }
        }

        private static bool IsSecretName(string n)
        {
            try
            {
                if (string.IsNullOrEmpty(n)) return false;
                return string.Equals(n, "key", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "apiKey", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "api_key", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "accessToken", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "refreshToken", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "authorization", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "secret", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "token", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "password", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "passwd", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(n, "bearer", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static bool IsSecretValue(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return false;
                if (s.StartsWith("sk-", StringComparison.Ordinal)) return true;
                if (s.IndexOf("xoxb-", StringComparison.Ordinal) >= 0) return true;
                if (s.IndexOf("xoxa-", StringComparison.Ordinal) >= 0) return true;
                if (s.IndexOf("xoxp-", StringComparison.Ordinal) >= 0) return true;
                if (s.IndexOf("AKIA", StringComparison.Ordinal) >= 0) return true;
                if (s.IndexOf("ghp_", StringComparison.Ordinal) >= 0) return true;
                if (s.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
            catch { return false; }
        }

        private static object ScrubSecrets(object payload)
        {
            try
            {
                var jt = payload == null ? null : Newtonsoft.Json.Linq.JToken.FromObject(payload);
                if (jt == null) return payload;
                try
                {
                    var jv = jt as Newtonsoft.Json.Linq.JValue;
                    if (jv != null)
                    {
                        try
                        {
                            if (jv.Type == Newtonsoft.Json.Linq.JTokenType.String && IsSecretValue(jv.Value as string))
                                return new Newtonsoft.Json.Linq.JValue("***");
                        }
                        catch { }
                        return jt;
                    }
                }
                catch { }
                try
                {
                    var jp = jt as Newtonsoft.Json.Linq.JProperty;
                    if (jp != null)
                    {
                        try
                        {
                            if (IsSecretName(jp.Name))
                            {
                                try { jp.Value = new Newtonsoft.Json.Linq.JValue("***"); } catch { }
                            }
                            else
                            {
                                var vs = jp.Value as Newtonsoft.Json.Linq.JValue;
                                if (vs != null && vs.Type == Newtonsoft.Json.Linq.JTokenType.String && IsSecretValue(vs.Value as string))
                                {
                                    try { jp.Value = new Newtonsoft.Json.Linq.JValue("***"); } catch { }
                                }
                            }
                        }
                        catch { }
                        return jt;
                    }
                }
                catch { }
                try
                {
                    foreach (var p in ((Newtonsoft.Json.Linq.JContainer)jt).DescendantsAndSelf().OfType<Newtonsoft.Json.Linq.JProperty>())
                    {
                        try
                        {
                            if (IsSecretName(p.Name))
                            {
                                try { p.Value = new Newtonsoft.Json.Linq.JValue("***"); } catch { }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
                try
                {
                    foreach (var v in ((Newtonsoft.Json.Linq.JContainer)jt).DescendantsAndSelf().OfType<Newtonsoft.Json.Linq.JValue>())
                    {
                        try
                        {
                            if (v.Type == Newtonsoft.Json.Linq.JTokenType.String && IsSecretValue(v.Value as string))
                            {
                                try { v.Value = "***"; } catch { }
                            }
                        }
                        catch { }
                    }
                }
                catch { }
                return jt;
            }
            catch { return "[unserializable]"; }
        }
    }
}
