using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Forge.Providers
{
    public class OpenCodeCliClient : IProviderClient
    {
        private static readonly TimeSpan CliTimeout = TimeSpan.FromMinutes(10);
        private const int MaxText = 200000;
        private const int MaxLine = 65536;
        private const int MaxDelta = 16384;
        private const string TimeoutMessage = "Provider request timed out after 10 minutes — the model is overloaded; try again or switch to a faster model.";
        private readonly string _baseUrl;
        private readonly string _defaultModel;

        public OpenCodeCliClient(string apiKey, string baseUrl = "https://opencode.ai/zen/v1", string defaultModel = null)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl) ? "https://opencode.ai/zen/v1" : baseUrl.TrimEnd('/');
            _defaultModel = defaultModel;
        }

        public string Id { get { return "opencode"; } }

        public static bool IsKeylessCliRoute(string slug, string baseUrl, string key)
        {
            string s = (slug ?? "").Trim();
            if (!string.Equals(s, "opencode", StringComparison.OrdinalIgnoreCase)) return false;
            string k = (key ?? "").Trim();
            if (k.Length != 0 && !string.Equals(k, "public", StringComparison.OrdinalIgnoreCase)) return false;
            string bu = (baseUrl ?? "").Trim().ToLowerInvariant();
            if (bu.Length == 0) return false;
            if (bu.IndexOf("opencode.ai/zen") < 0) return false;
            if (bu.IndexOf("/zen/go") >= 0) return false;
            return true;
        }

        public Task<ProviderResult> CompleteAsync(IReadOnlyList<ChatMessage> messages, ProviderOptions opts, CancellationToken ct)
        {
            return RunAsync(messages, opts, ct, null);
        }

        public Task<ProviderResult> CompleteStreamingAsync(IReadOnlyList<ChatMessage> messages, ProviderOptions opts, CancellationToken ct, Action<string, string> onDelta)
        {
            return RunAsync(messages, opts, ct, onDelta);
        }

        private async Task<ProviderResult> RunAsync(IReadOnlyList<ChatMessage> messages, ProviderOptions opts, CancellationToken ct, Action<string, string> onDelta)
        {
            if (messages == null) throw new ArgumentNullException("messages");
            ct.ThrowIfCancellationRequested();
            string model = (opts != null && !string.IsNullOrWhiteSpace(opts.Model)) ? opts.Model : _defaultModel;
            if (string.IsNullOrWhiteSpace(model))
                throw new ProviderException("No model selected for " + ProviderFactory.DisplayNameFor(Id, _baseUrl) + " — pick one in the model picker (▲), then resend.");
            string bare = StripPrefix(model);
            if (string.IsNullOrWhiteSpace(bare))
                throw new ProviderException("No model selected for " + ProviderFactory.DisplayNameFor(Id, _baseUrl) + " — pick one in the model picker (▲), then resend.");
            string prompt = BuildPrompt(messages);
            string sid = null;
            try { sid = opts != null ? opts.SessionId : null; } catch { sid = null; }
            if (sid != null) sid = sid.Trim();
            if (!string.IsNullOrEmpty(sid) && !sid.StartsWith("ses_", StringComparison.Ordinal)) sid = null;
            string exe = ResolveCliPath();
            if (exe == null)
                throw new ProviderException("OpenCode CLI not found — install the OpenCode CLI and ensure `opencode` is on PATH, then resend.");
            string workdir = null;
            try
            {
                try
                {
                    string sweepRoot = Path.Combine(Path.GetTempPath(), "forge-cli-run");
                    if (Directory.Exists(sweepRoot))
                    {
                        string[] oldDirs = null;
                        try { oldDirs = Directory.GetDirectories(sweepRoot); } catch { oldDirs = null; }
                        if (oldDirs != null)
                        {
                            int scanned = 0;
                            int deleted = 0;
                            DateTime cutoff = DateTime.UtcNow - TimeSpan.FromHours(24);
                            foreach (string d in oldDirs)
                            {
                                if (scanned >= 128 || deleted >= 16) break;
                                scanned++;
                                try
                                {
                                    if (Directory.GetLastWriteTimeUtc(d) < cutoff)
                                    {
                                        Directory.Delete(d, true);
                                        deleted++;
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { }
                workdir = Path.Combine(Path.GetTempPath(), "forge-cli-run", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(workdir);
            }
            catch (Exception ex) { throw new ProviderException("Provider request failed (temporary workspace could not be created) — try again. (detail: " + Truncate(ex.Message) + ")", ex); }
            bool viaCmd = exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || exe.EndsWith(".bat", StringComparison.OrdinalIgnoreCase);
            // Prompt is delivered via stdin (CLI reads the message from stdin when no
            // message arg is given). Never put user content in argv: Windows caps the
            // command line at 32767 chars (cmd.exe at 8191) and Forge's real prompts
            // (system + CAD context + history) exceed that, which hung runs.
            string args = BuildArgs(bare, sid);
            var psi = new ProcessStartInfo();
            if (viaCmd)
            {
                psi.FileName = "cmd.exe";
                psi.Arguments = "/s /c \"" + "\"" + exe + "\" " + args + "\"";
            }
            else
            {
                psi.FileName = exe;
                psi.Arguments = args;
            }
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.WorkingDirectory = workdir;
            ScrubChildEnv(psi);
            try { psi.EnvironmentVariables["CI"] = "true"; psi.EnvironmentVariables["TERM"] = "dumb"; psi.EnvironmentVariables["NO_COLOR"] = "1"; } catch { }
            Process proc = null;
            bool timedOut = false;
            Timer timer = null;
            CancellationTokenRegistration ctr = default(CancellationTokenRegistration);
            bool ctrInit = false;
            try
            {
                proc = new Process();
                proc.StartInfo = psi;
                try { proc.Start(); }
                catch (Exception ex) { throw new ProviderException("OpenCode CLI could not be started (" + Truncate(ex.Message) + ") — reinstall the OpenCode CLI and try again.", ex); }
                Task stdinTask = null;
                try
                {
                    string stdinPrompt = prompt ?? "";
                    StreamWriter stdinWriter = null;
                    try { stdinWriter = proc.StandardInput; } catch { stdinWriter = null; }
                    if (stdinWriter != null)
                    {
                        stdinTask = Task.Run(async () =>
                        {
                            try { await stdinWriter.WriteAsync(stdinPrompt).ConfigureAwait(false); }
                            catch { }
                            try { stdinWriter.Close(); } catch { }
                        });
                    }
                }
                catch { try { proc.StandardInput.Close(); } catch { } }
                timer = new Timer(delegate(object state) { timedOut = true; KillTree(proc); }, null, CliTimeout, Timeout.InfiniteTimeSpan);
                if (timedOut) { KillTree(proc); throw new ProviderException(TimeoutMessage); }
                var err = new StringBuilder(1024);
                try
                {
                    proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        try { if (e.Data != null && err.Length < 8192) err.AppendLine(e.Data); }
                        catch { }
                    };
                }
                catch { }
                try { proc.BeginErrorReadLine(); } catch { }
                var answer = new StringBuilder(8192);
                long tokIn = 0, tokOut = 0;
                ctr = ct.Register(() => KillTree(proc));
                ctrInit = true;
                try
                {
                    string line;
                    while ((line = await ReadLineCappedAsync(proc.StandardOutput).ConfigureAwait(false)) != null)
                    {
                        ct.ThrowIfCancellationRequested();
                        if (timedOut) break;
                        string gatewayError = HandleLine(line, answer, ref tokIn, ref tokOut, onDelta);
                        if (gatewayError != null) { KillTree(proc); throw new ProviderException(gatewayError); }
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (ObjectDisposedException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
                catch (IOException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
                // Prompt was handed to stdin above; by stdout-EOF the write has
                // completed or faulted (proc death breaks the pipe). Observe it here
                // so a failed delivery surfaces via the exit-code/output checks below.
                try { if (stdinTask != null) await stdinTask.ConfigureAwait(false); } catch { }
                ct.ThrowIfCancellationRequested();
                if (timedOut) throw new ProviderException(TimeoutMessage);
                try
                {
                    int waited = 0;
                    while (!proc.HasExited && waited < 30000)
                    {
                        ct.ThrowIfCancellationRequested();
                        if (timedOut) break;
                        if (proc.WaitForExit(200)) break;
                        waited += 200;
                    }
                    if (ct.IsCancellationRequested) ct.ThrowIfCancellationRequested();
                    if (!proc.HasExited)
                    {
                        if (!timedOut)
                        {
                            timedOut = true;
                            KillTree(proc);
                        }
                        throw new ProviderException(TimeoutMessage);
                    }
                }
                catch (ProviderException) { throw; }
                catch (OperationCanceledException) { throw; }
                catch (ObjectDisposedException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
                catch (IOException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
                catch (Exception ex) { throw new ProviderException("OpenCode CLI run failed (" + Truncate(ex.Message) + ") — try again; if it repeats, switch model.", ex); }
                if (timedOut) throw new ProviderException(TimeoutMessage);
                ct.ThrowIfCancellationRequested();
                int code = 0;
                try { code = proc.ExitCode; } catch { code = 0; }
                if (code != 0)
                {
                    string detail = null;
                    try { detail = err.ToString().Trim(); } catch { detail = null; }
                    if (string.IsNullOrWhiteSpace(detail)) detail = "exit code " + code;
                    else if (detail.Length > 500) detail = detail.Substring(0, 500) + "…";
                    string partial = null;
                    try { partial = answer.Length > 500 ? answer.ToString(0, 500) + "…" : answer.ToString(); } catch { partial = null; }
                    string msg = "OpenCode CLI run failed (" + detail + ")";
                    if (!string.IsNullOrWhiteSpace(partial)) msg += " partial output: " + partial;
                    msg += " — try again; if it repeats, switch model.";
                    throw new ProviderException(msg);
                }
                string text = answer.ToString();
                if (string.IsNullOrWhiteSpace(text))
                    throw new ProviderException("Provider returned no content — try again or rephrase.");
                return new ProviderResult { Text = text, Reasoning = null, TokIn = tokIn, TokOut = tokOut, Model = "opencode/" + bare, ToolCalls = null };
            }
            finally
            {
                try { if (ctrInit) ctr.Dispose(); } catch { }
                try { if (timer != null) timer.Dispose(); } catch { }
                try { if (proc != null) proc.Dispose(); } catch { }
                try { if (!string.IsNullOrEmpty(workdir) && Directory.Exists(workdir)) Directory.Delete(workdir, true); } catch { }
            }
        }

        private static string HandleLine(string line, StringBuilder answer, ref long tokIn, ref long tokOut, Action<string, string> onDelta)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string t = line.Trim();
            if (t.Length == 0 || t[0] != '{') return null;
            JObject o;
            try { o = JObject.Parse(t); }
            catch { return null; }
            try
            {
                JToken errTok = o["error"];
                if (errTok != null && errTok.Type != JTokenType.Null)
                {
                    if (errTok.Type == JTokenType.Object)
                    {
                        string em = (string)((JObject)errTok)["message"];
                        string et = (string)((JObject)errTok)["type"];
                        if (!string.IsNullOrWhiteSpace(em)) return em.Trim();
                        if (!string.IsNullOrWhiteSpace(et)) return et.Trim();
                    }
                    else if (errTok.Type == JTokenType.String)
                    {
                        string es = (string)errTok;
                        if (!string.IsNullOrWhiteSpace(es)) return es.Trim();
                    }
                    return t.Length > 500 ? t.Substring(0, 500) + "…" : t;
                }
                string kind = (string)o["type"];
                if (string.Equals(kind, "error", StringComparison.OrdinalIgnoreCase))
                {
                    string em2 = (string)o["message"];
                    if (!string.IsNullOrWhiteSpace(em2)) return em2.Trim();
                    return t.Length > 500 ? t.Substring(0, 500) + "…" : t;
                }
                if (string.Equals(kind, "text", StringComparison.OrdinalIgnoreCase))
                {
                    string piece = null;
                    JObject part = o["part"] as JObject;
                    if (part != null) piece = (string)part["text"];
                    if (piece == null) piece = (string)o["text"];
                    if (!string.IsNullOrEmpty(piece))
                    {
                        if (answer.Length < MaxText) answer.Append(piece.Length + answer.Length > MaxText ? piece.Substring(0, MaxText - answer.Length) : piece);
                        try { if (onDelta != null) onDelta("content", piece.Length > MaxDelta ? piece.Substring(0, MaxDelta) : piece); } catch { }
                    }
                    return null;
                }
                if (string.Equals(kind, "step_finish", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        JObject part2 = o["part"] as JObject;
                        JToken usage = o["usage"] ?? o["tokens"] ?? (part2 != null ? part2["tokens"] : null) ?? (part2 != null ? part2["usage"] : null);
                        JObject uo = usage as JObject;
                        if (uo != null)
                        {
                            long? pi = (long?)uo["input"] ?? (long?)uo["prompt_tokens"] ?? (long?)uo["input_tokens"];
                            long? po = (long?)uo["output"] ?? (long?)uo["completion_tokens"] ?? (long?)uo["output_tokens"];
                            if (pi.HasValue) tokIn = pi.Value;
                            if (po.HasValue) tokOut = po.Value;
                        }
                    }
                    catch { }
                    return null;
                }
            }
            catch { }
            return null;
        }

        private static string BuildPrompt(IReadOnlyList<ChatMessage> messages)
        {
            var parts = new List<string>();
            var roles = new List<string>();
            foreach (var m in messages)
            {
                if (m == null || m.Content == null) continue;
                parts.Add(m.Content);
                roles.Add(string.IsNullOrEmpty(m.Role) ? "user" : m.Role);
            }
            if (parts.Count == 0) return "";
            if (parts.Count == 1) return parts[0];
            var sb = new StringBuilder();
            for (int i = 0; i < parts.Count; i++)
            {
                if (sb.Length > 0) sb.Append("\n\n");
                string r = (roles[i] ?? "user").Trim().ToLowerInvariant();
                if (r == "system") sb.Append(parts[i]);
                else
                {
                    string label = r.Length > 0 ? char.ToUpperInvariant(r[0]) + r.Substring(1) : "User";
                    sb.Append(label);
                    sb.Append(": ");
                    sb.Append(parts[i]);
                }
            }
            return sb.ToString();
        }

        private static string StripPrefix(string model)
        {
            string m = (model ?? "").Trim();
            if (m.StartsWith("opencode/", StringComparison.OrdinalIgnoreCase)) m = m.Substring("opencode/".Length);
            return m.Trim();
        }

        private static string BuildArgs(string bare, string sid)
        {
            var sb = new StringBuilder();
            sb.Append("run --standalone --model ");
            sb.Append(QuoteArg("opencode/" + bare));
            sb.Append(" --format json --archived");
            if (!string.IsNullOrWhiteSpace(sid)) { sb.Append(" --session "); sb.Append(QuoteArg(sid.Trim())); }
            return sb.ToString();
        }

        private static string QuoteArg(string s)
        {
            if (s == null) s = "";
            if (s.Length == 0) return "\"\"";
            bool need = false;
            foreach (char c in s)
            {
                if (char.IsWhiteSpace(c) || c == '"' || c == '\'') { need = true; break; }
            }
            if (!need) return s;
            var sb = new StringBuilder();
            sb.Append('"');
            int bs = 0;
            foreach (char c in s)
            {
                if (c == '\\') { bs++; continue; }
                if (c == '"') { sb.Append('\\', bs * 2 + 1); sb.Append('"'); }
                else { sb.Append('\\', bs); sb.Append(c); }
                bs = 0;
            }
            sb.Append('\\', bs * 2);
            sb.Append('"');
            return sb.ToString();
        }

        private static string ResolveCliPath()
        {
            List<string> dirs = new List<string>();
            try
            {
                string path = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(path)) dirs.AddRange(path.Split(Path.PathSeparator));
            }
            catch { }
            bool isWin = false;
            try { isWin = Environment.OSVersion.Platform == PlatformID.Win32NT; } catch { isWin = true; }
            if (!isWin)
            {
                foreach (string d in dirs)
                {
                    if (string.IsNullOrWhiteSpace(d)) continue;
                    string udir = d.Trim().Trim('"');
                    string ufull = null;
                    try { ufull = Path.Combine(udir, "opencode"); } catch { ufull = null; }
                    if (ufull == null) continue;
                    try { if (File.Exists(ufull)) return ufull; } catch { }
                }
                return null;
            }
            List<string> cleaned = new List<string>();
            foreach (string d in dirs)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                try { cleaned.Add(d.Trim().Trim('"')); } catch { }
            }
            foreach (string dir in cleaned)
            {
                string direct = null;
                try { direct = Path.Combine(dir, "opencode.exe"); } catch { direct = null; }
                if (direct != null)
                {
                    try { if (File.Exists(direct)) return direct; } catch { }
                }
                string sibling = null;
                try { sibling = Path.Combine(dir, "node_modules", "@opencode", "cli", "bin", "opencode.exe"); } catch { sibling = null; }
                if (sibling != null)
                {
                    try { if (File.Exists(sibling)) return sibling; } catch { }
                }
            }
            string fallback = null;
            foreach (string dir in cleaned)
            {
                string cmd = null;
                try { cmd = Path.Combine(dir, "opencode.cmd"); } catch { cmd = null; }
                if (cmd != null && fallback == null)
                {
                    try { if (File.Exists(cmd)) fallback = cmd; } catch { }
                }
                string bat = null;
                try { bat = Path.Combine(dir, "opencode.bat"); } catch { bat = null; }
                if (bat != null && fallback == null)
                {
                    try { if (File.Exists(bat)) fallback = bat; } catch { }
                }
                string plain = null;
                try { plain = Path.Combine(dir, "opencode"); } catch { plain = null; }
                if (plain != null && fallback == null)
                {
                    try { if (File.Exists(plain)) fallback = plain; } catch { }
                }
                if (fallback != null) break;
            }
            return fallback;
        }

        private static async Task<string> ReadLineCappedAsync(StreamReader reader)
        {
            StringBuilder sb = null;
            char[] buf = new char[1];
            while (true)
            {
                int n = await reader.ReadAsync(buf, 0, 1).ConfigureAwait(false);
                if (n <= 0)
                {
                    if (sb == null) return null;
                    return sb.ToString();
                }
                char c = buf[0];
                if (c == '\r') continue;
                if (c == '\n')
                {
                    if (sb == null) return "";
                    return sb.ToString();
                }
                if (sb == null) sb = new StringBuilder(256);
                if (sb.Length < MaxLine) sb.Append(c);
            }
        }

        private static void ScrubChildEnv(ProcessStartInfo psi)
        {
            List<string> drop = new List<string>();
            try
            {
                foreach (System.Collections.DictionaryEntry kv in psi.EnvironmentVariables)
                {
                    string k = kv.Key as string;
                    if (k == null) continue;
                    if (k.StartsWith("FORGE_PROVIDER_KEY", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "OPENCODE_API_KEY", StringComparison.OrdinalIgnoreCase)) drop.Add(k);
                }
            }
            catch { }
            foreach (string k in drop) { try { psi.EnvironmentVariables.Remove(k); } catch { } }
        }

        private static void KillTree(Process proc)
        {
            int id = 0;
            try
            {
                if (proc == null || proc.HasExited) return;
                id = proc.Id;
            }
            catch { return; }
            try
            {
                var killPsi = new ProcessStartInfo("taskkill", "/PID " + id + " /T /F");
                killPsi.CreateNoWindow = true;
                killPsi.UseShellExecute = false;
                using (var killer = Process.Start(killPsi))
                {
                    try { if (killer != null && !killer.WaitForExit(5000)) { try { killer.Kill(); } catch { } } } catch { }
                }
            }
            catch { }
            try { if (!proc.HasExited) proc.Kill(); } catch { }
        }

        private static string Truncate(string s)
        {
            if (s == null) return "";
            return s.Length > 500 ? s.Substring(0, 500) + "…" : s;
        }
    }
}
