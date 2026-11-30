using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Forge.SolidWorks
{
    /// <summary>
    /// Anonymous usage data — strictly opt-in and OFF by default (privacy-first). Fire-and-forget:
    /// it NEVER blocks or delays an operation, NEVER throws, and NEVER sends anything from the user's
    /// documents (no file names, paths, part names, or geometry — only counts, codes, versions,
    /// durations, and the user's own feedback words). Silent if offline or when sharing is OFF.
    /// The Settings "Usage data" toggle (or saying "share data on/off") flips <see cref="Enabled"/>,
    /// which is persisted in %APPDATA%\Forge\settings.json so the choice sticks across sessions.
    /// </summary>
    internal static class Telemetry
    {
        private const string Url = "https://www.getforge.build/api/usage/event";

        /// <summary>Opt-in switch, persisted. OFF by default — Log() is a no-op until the user enables it.</summary>
        public static bool Enabled
        {
            get { return ForgeData.ShareUsage; }
            set { string err; try { ForgeData.TrySetShareUsage(value, out err); } catch { } }
        }

        private static readonly HttpClient Http = MakeClient();
        private static HttpClient MakeClient()
        {
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            return c;
        }

        private static void ApplyAuth(HttpRequestMessage req)
        {
            string key = null;
            try { key = ForgeConfig.ApiKey; } catch { key = null; }
            if (!string.IsNullOrEmpty(key)) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        }

        // Free-text fields can carry whatever the user typed (paths, dims, names) — redact
        // file-like tokens and cap length so payloads stay anonymous even when ON.
        private static string RedactSecrets(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"sk-[A-Za-z0-9\-_]{8,}", "[REDACTED]"); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"xox[bap]-[A-Za-z0-9\-]+", "[REDACTED]"); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"AKIA[0-9A-Z]{16}", "[REDACTED]"); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"ghp_[A-Za-z0-9]{8,}", "[REDACTED]"); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"Bearer\s+[A-Za-z0-9\-._~+/=]+", "Bearer [REDACTED]", System.Text.RegularExpressions.RegexOptions.IgnoreCase); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"(apiKey|accessToken|refreshToken|authorization|secret)(\s*[""']?\s*[:=]\s*[""']?)([^\s""',;}\]]+)", "$1$2[REDACTED]", System.Text.RegularExpressions.RegexOptions.IgnoreCase); } catch { }
            return s;
        }

        private static string Scrub(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            try { s = RedactSecrets(s); } catch { }
            try { s = System.Text.RegularExpressions.Regex.Replace(s, @"[\w\-]+\.(sldprt|sldasm|slddrw|step|stp|iges|igs|x_t)\b", "<file>", System.Text.RegularExpressions.RegexOptions.IgnoreCase); } catch { }
            s = s.Trim();
            if (s.Length > max) s = s.Substring(0, max);
            return s;
        }

        private static string ScrubWithNames(string s, IEnumerable<string> names, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            try
            {
                string m = s;
                try { if (names != null) m = ForgeData.Mask(m, names); } catch { m = s; }
                return Scrub(m, max);
            }
            catch { try { return Scrub(s, max); } catch { return null; } }
        }

        public static void Log(
            string eventType,
            bool? success = null,
            int? partsCount = null,
            int? featuresCount = null,
            long? durationMs = null,
            string swVersion = null,
            string errorCode = null,
            int? sentiment = null,
            string feedback = null,
            long? tokensIn = null,
            long? tokensOut = null,
            string modelName = null,
            int? llmCalls = null,
            int? cacheHits = null,
            double? estCostUsd = null,
            int? opsUsed = null,
            string questionType = null,
            string questionSummary = null,
            IEnumerable<string> componentNames = null)
        {
            try
            {
                if (!Enabled) return;   // usage sharing OFF — nothing leaves this machine

                var payload = new
                {
                    event_type = eventType,
                    success,
                    parts_count = partsCount,
                    features_count = featuresCount,
                    duration_ms = durationMs,
                    sw_version = swVersion,
                    error_code = errorCode,
                    sentiment,
                    feedback = ScrubWithNames(feedback, componentNames, 300),
                    tokens_in = tokensIn,
                    tokens_out = tokensOut,
                    model_name = modelName,
                    llm_calls_count = llmCalls,
                    cache_hits = cacheHits,
                    est_cost_usd = estCostUsd,
                    ops_used = opsUsed,
                    question_type = questionType,
                    question_summary = ScrubWithNames(questionSummary, componentNames, 120)
                };
                string json = JsonConvert.SerializeObject(payload);

                // Detach: telemetry must never sit on the operation's thread.
                Task.Run(async () =>
                {
                    try
                    {
                        if (!Enabled) return;
                        using (var req = new HttpRequestMessage(HttpMethod.Post, Url))
                        {
                            ApplyAuth(req);
                            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                            using (await Http.SendAsync(req)) { }
                        }
                    }
                    catch { /* offline / blocked — swallow, telemetry is best-effort */ }
                });
            }
            catch { /* never let telemetry surface */ }
        }
    }
}
