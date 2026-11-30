using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    /// <summary>
    /// Forge data foundation (per the data contract in docs/DATA.md). Anonymous install ID that survives add-in
    /// updates (%APPDATA%, not the DLL folder), name-masking enforced BEFORE anything is stored, opt-in settings
    /// (default OFF), assembly-class bucketing, per-run time-saved heuristic, and ONE append-only event log that
    /// feeds telemetry + Layer 3 replay + the failures file. HARD EXCLUSIONS are enforced here in code: no geometry,
    /// no dimensions, no file names, no feature tree, no raw component names, no screenshots, no BOM.
    /// </summary>
    public static class ForgeData
    {
        public const int SchemaVersion = 1;
        public const string AddinVersion = "2026.07.21";  // bump when a new DLL ships; compared to /api/version

        // ---- update channel: returns a "new build available" notice if the server version is newer, else null ----
        public static async Task<string> UpdateNotice()
        {
            try { if (!Telemetry.Enabled) return null; } catch { return null; } // defense in depth: no background egress when sharing is off, regardless of caller
            try
            {
                var j = await Cloud.GetJsonAsync("https://www.getforge.build/api/version");
                string v = (string)j["version"];
                if (!string.IsNullOrEmpty(v) && string.CompareOrdinal(v, AddinVersion) > 0)
                    return "A newer Forge build (" + v + ") is available — " + (string)j["notes"] + " Download: " + (string)j["download_url"];
            }
            catch { }
            return null;
        }

        // ---- one-line summary of the data contract, for the panel privacy control ----
        public static string PrivacySummary() =>
            (ShareUsage ? "Anonymous usage sharing is ON" : "Anonymous usage sharing is OFF") +
            ". Collected (when ON): masked commands, what Forge understood, verified outcome, part-count buckets, time saved — tied only to an anonymous install ID. " +
            "Usage telemetry never includes: geometry, dimensions, file names, part names, screenshots, or BOM. " +
            "With sharing OFF, anonymous usage events stop, but hosted intent parsing and provider calls still send the redacted prompt, dimension names/values, feature/dependency names, component names, positions/materials, and recent prompts to getforge.build / the chosen provider. Say 'share data off' or 'share data on' to change it.";
        private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge");
        private static string P(string f) => Path.Combine(Dir, f);

        // ---- anonymous install ID (stable across DLL updates; no account, no PII) ----
        private static string _install;
        public static string InstallId
        {
            get
            {
                if (_install != null) return _install;
                try
                {
                    Directory.CreateDirectory(Dir);
                    var f = P("install-id.txt");
                    if (File.Exists(f)) _install = File.ReadAllText(f).Trim();
                    if (string.IsNullOrEmpty(_install)) { _install = Guid.NewGuid().ToString("N"); File.WriteAllText(f, _install); }
                }
                catch { _install = "anon"; }
                return _install;
            }
        }

        private static volatile bool _shareUsage;
        private static volatile bool _shareUsageLoaded;
        private static DateTime _settingsStampUtc;
        private static long _settingsLen;
        static ForgeData()
        {
            try { SweepTmpOrphans(); } catch { }
            try
            {
                var f = P("settings.json");
                if (File.Exists(f))
                {
                    try { _shareUsage = (bool?)(JObject.Parse(File.ReadAllText(f))["shareUsage"]) ?? false; }
                    catch { _shareUsage = false; }
                    try { FileInfo sfi = new FileInfo(f); _settingsStampUtc = File.GetLastWriteTimeUtc(f); _settingsLen = sfi.Length; }
                    catch { _settingsStampUtc = DateTime.MinValue; _settingsLen = -1; }
                }
                else { _shareUsage = false; _settingsStampUtc = DateTime.MinValue; _settingsLen = -1; }
            }
            catch { _shareUsage = false; _settingsStampUtc = DateTime.MinValue; _settingsLen = -1; }
            _shareUsageLoaded = true;
        }
        // ---- opt-in (default OFF). OFF => zero events leave the machine. ----
        public static bool ShareUsage
        {
                get
                {
                    if (!_shareUsageLoaded) return false;
                    try
                    {
                        string p = P("settings.json");
                        DateTime stamp;
                        long len;
                        try
                        {
                            FileInfo fi = new FileInfo(p);
                            if (!fi.Exists) { stamp = DateTime.MinValue; len = -1; }
                            else { stamp = fi.LastWriteTimeUtc; len = fi.Length; }
                        }
                        catch { return _shareUsage; }
                        if (stamp == _settingsStampUtc && len == _settingsLen) return _shareUsageLoaded ? _shareUsage : false;
                        bool exists = false;
                        string text = null;
                        DateTime stamp2 = stamp;
                        long len2 = len;
                        try
                        {
                            exists = File.Exists(p);
                            if (exists) text = File.ReadAllText(p);
                            try
                            {
                                FileInfo sfi = new FileInfo(p);
                                if (sfi.Exists) { stamp2 = sfi.LastWriteTimeUtc; len2 = sfi.Length; }
                                else { exists = false; text = null; stamp2 = DateTime.MinValue; len2 = -1; }
                            }
                            catch { }
                        }
                        catch { exists = false; text = null; }
                        bool value = false;
                        if (exists && text != null)
                        {
                            try { value = (bool?)(JObject.Parse(text)["shareUsage"]) ?? false; }
                            catch { value = false; }
                        }
                        lock (_lock)
                        {
                            try
                            {
                                if (stamp != _settingsStampUtc || len != _settingsLen)
                                {
                                    DateTime curStamp = DateTime.MinValue;
                                    long curLen = -1;
                                    try
                                    {
                                        FileInfo curFi = new FileInfo(p);
                                        if (curFi.Exists) { curStamp = curFi.LastWriteTimeUtc; curLen = curFi.Length; }
                                    }
                                    catch { return _shareUsageLoaded ? _shareUsage : false; }
                                    if (curStamp != stamp2 || curLen != len2)
                                    {
                                        try
                                        {
                                            bool reExists = File.Exists(p);
                                            string reText = reExists ? File.ReadAllText(p) : null;
                                            DateTime reStamp = DateTime.MinValue;
                                            long reLen = -1;
                                            try
                                            {
                                                FileInfo reFi = new FileInfo(p);
                                                if (reFi.Exists) { reStamp = reFi.LastWriteTimeUtc; reLen = reFi.Length; }
                                                else { reExists = false; reText = null; }
                                            }
                                            catch { return false; }
                                            DateTime reVerifyStamp = DateTime.MinValue;
                                            long reVerifyLen = -1;
                                            try
                                            {
                                                FileInfo reVerifyFi = new FileInfo(p);
                                                if (reVerifyFi.Exists) { reVerifyStamp = reVerifyFi.LastWriteTimeUtc; reVerifyLen = reVerifyFi.Length; }
                                            }
                                            catch { return false; }
                                            if (reVerifyStamp != reStamp || reVerifyLen != reLen) return false;
                                            if (reExists && reText != null)
                                            {
                                                try { value = (bool?)(JObject.Parse(reText)["shareUsage"]) ?? false; }
                                                catch { value = false; }
                                            }
                                            else value = false;
                                            stamp2 = reStamp;
                                            len2 = reLen;
                                        }
                                        catch { return false; }
                                    }
                                    _shareUsage = value;
                                    _settingsStampUtc = stamp2;
                                    _settingsLen = len2;
                                    _shareUsageLoaded = true;
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                    return _shareUsageLoaded ? _shareUsage : false;
                }
                set
                {
                    string ignored;
                    TrySetShareUsage(value, out ignored);
                }
            }

        public static bool TrySetShareUsage(bool value, out string error)
        {
            error = null;
            try { SweepTmpOrphans(); } catch { }
            try
            {
                Directory.CreateDirectory(Dir);
                string p = P("settings.json");
                string tmp = p + "." + Guid.NewGuid().ToString("N") + ".tmp";
                bool placed = false;
                string failDetail = null;
                try
                {
                    File.WriteAllText(tmp, new JObject { ["shareUsage"] = value }.ToString());
                    if (File.Exists(p))
                    {
                        try { File.Replace(tmp, p, null); placed = true; }
                        catch (Exception replaceEx)
                        {
                            try { File.Copy(tmp, p, true); placed = true; }
                            catch (Exception copyEx) { failDetail = copyEx.Message; placed = false; }
                            try { File.Delete(tmp); } catch { }
                            if (!placed && failDetail == null) failDetail = replaceEx.Message;
                        }
                    }
                    else
                    {
                        try { File.Move(tmp, p); placed = true; }
                        catch (Exception moveEx)
                        {
                            try
                            {
                                if (File.Exists(p))
                                {
                                    try { File.Copy(tmp, p, true); placed = true; }
                                    catch { placed = false; }
                                    try { File.Delete(tmp); } catch { }
                                }
                                else throw moveEx;
                            }
                            catch { placed = false; failDetail = moveEx.Message; }
                            if (!placed)
                            {
                                try { File.Delete(tmp); } catch { }
                            }
                        }
                    }
                }
                catch (Exception writeEx)
                {
                    try { File.Delete(tmp); } catch { }
                    error = "Couldn't save sharing preference (" + BoundDetail(writeEx.Message) + ") — try again.";
                    return false;
                }
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                if (!placed)
                {
                    error = "Couldn't save sharing preference (" + BoundDetail(failDetail ?? "write failed") + ") — try again.";
                    return false;
                }
                DateTime stamp = DateTime.MinValue;
                long len = -1;
                try { FileInfo sfi = new FileInfo(p); stamp = sfi.LastWriteTimeUtc; len = sfi.Length; }
                catch { }
                lock (_lock)
                {
                    _shareUsage = value;
                    _shareUsageLoaded = true;
                    _settingsStampUtc = stamp;
                    _settingsLen = len;
                }
                return true;
            }
            catch (Exception ex)
            {
                error = "Couldn't save sharing preference (" + BoundDetail(ex.Message) + ") — try again.";
                return false;
            }
        }
        private static string BoundDetail(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return "";
                s = s.Trim();
                return s.Length <= 200 ? s : s.Substring(0, 200);
            }
            catch { return ""; }
        }
        private static bool _tmpSwept;
        private static readonly object _tmpSweepLock = new object();
        private static void SweepTmpOrphans()
        {
            lock (_tmpSweepLock)
            {
                if (_tmpSwept) return;
                _tmpSwept = true;
            }
            try
            {
                string appForge = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge");
                string[] dirs = new string[] { Path.Combine(appForge, "agent"), appForge, Path.Combine(appForge, "keys") };
                DateTime cutoff = DateTime.UtcNow - TimeSpan.FromHours(24);
                foreach (string d in dirs)
                {
                    string[] files = null;
                    try
                    {
                        if (!Directory.Exists(d)) continue;
                        files = Directory.GetFiles(d, "*.tmp");
                    }
                    catch { continue; }
                    if (files == null) continue;
                    foreach (string f in files)
                    {
                        try
                        {
                            DateTime w = File.GetLastWriteTimeUtc(f);
                            if (w > cutoff) continue;
                            try { File.Delete(f); } catch { }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        // ---- NAME MASKING: replace any real component name (and file-name-looking tokens) with <part>. Applied
        //      before a prompt is ever logged or sent. Longer names first so substrings don't leak. ----
        public static string RedactSecrets(string s)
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

        public static string Mask(string prompt, IEnumerable<string> componentNames)
        {
            if (string.IsNullOrEmpty(prompt)) return prompt ?? "";
            string s = prompt;
            try
            {
                var names = (componentNames ?? Enumerable.Empty<string>())
                    .Where(n => !string.IsNullOrWhiteSpace(n) && n.Length >= 2)
                    .SelectMany(n => new[] { n, n.Contains("@") ? n.Substring(0, n.IndexOf('@')) : n, n.Contains("-") ? n.Substring(0, n.LastIndexOf('-')) : n })
                    .Distinct().OrderByDescending(n => n.Length);
                foreach (var n in names)
                    s = System.Text.RegularExpressions.Regex.Replace(s, System.Text.RegularExpressions.Regex.Escape(n), "<part>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                // strip anything that looks like a file name
                s = System.Text.RegularExpressions.Regex.Replace(s, @"[\w\-]+\.(sldprt|sldasm|slddrw|step|stp|iges|igs|x_t)", "<file>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                try { s = RedactSecrets(s); } catch { }
            }
            catch { }
            return s;
        }

        // ---- assembly class buckets (numbers only, no identities) ----
        public static string Bucket(int n)
        {
            if (n <= 0) return "0"; if (n <= 5) return "1-5"; if (n <= 25) return "6-25"; if (n <= 100) return "26-100";
            if (n <= 250) return "101-250"; if (n <= 1000) return "251-1000"; return "1000+";
        }

        // ---- per-run time-saved heuristic (seconds) vs a manual equivalent, per handler ----
        public static int TimeSavedSec(string handler, int itemCount)
        {
            switch ((handler ?? "").ToLowerInvariant())
            {
                case "set_material": case "material": return itemCount * 25;   // ~25s/part manually
                case "mate": return itemCount * 45;                            // ~45s/fastener
                case "mirror": return 90; case "explode": return 60; case "collapse": return 20;
                case "simplify": return itemCount * 20; case "resize": return itemCount * 30;
                case "isolate": return 30; case "scan": return 120;            // manual audit
                default: return 30;
            }
        }

        // ---- ONE event log. Appends locally ALWAYS (Layer 3 replay + failures review), and posts to the cloud only
        //      when ShareUsage is ON. Everything here is already masked/bucketed — hard exclusions enforced above. ----
        public static void LogEvent(string handler, string maskedPrompt, IntentPlan plan, string outcome, bool verifiedOk,
            int itemCount, int componentCount, int fastenerCount, int mateCount, string swBuild, long durationMs, string errorCode = null)
        {
            try
            {
                var ev = new JObject
                {
                    ["schema_version"] = SchemaVersion,
                    ["ts"] = DateTime.UtcNow.ToString("o"),
                    ["install_id"] = InstallId,
                    ["handler"] = handler,
                    ["prompt_masked"] = maskedPrompt,
                    ["parse"] = plan == null ? null : new JObject
                    {
                        ["ops"] = plan.Operations?.Count ?? 0,
                        ["actions"] = new JArray((plan.Operations ?? new List<IntentOperation>()).Select(o => o.Action)),
                        ["ambiguities"] = plan.Ambiguities?.Count ?? 0,
                        ["confidence"] = plan.Confidence
                    },
                    ["outcome"] = outcome,          // executed | asked | refused | error
                    ["verified"] = verifiedOk,
                    ["error_code"] = errorCode,
                    ["followup"] = (string)null,     // set later by RecordFollowup (accepted/undone/retried/rephrased)
                    ["comp_bucket"] = Bucket(componentCount),
                    ["fastener_bucket"] = Bucket(fastenerCount),
                    ["mate_bucket"] = Bucket(mateCount),
                    ["time_saved_sec"] = TimeSavedSec(handler, itemCount),
                    ["duration_ms"] = durationMs,
                    ["sw_build"] = swBuild,
                    ["tokens_in_today"] = IntentRate.TokensInToday,
                    ["tokens_out_today"] = IntentRate.TokensOutToday
                };
                Append("events.jsonl", ev);
                if (errorCode != null || outcome == "error") Append("failures.jsonl", ev);  // Rule #12: failures -> Layer 3 cases

                if (ShareUsage)
                {
                    string json = ev.ToString(Formatting.None);
                    Task.Run(async () => { try { if (!ShareUsage) return; await Cloud.PostAsync("https://www.getforge.build/api/telemetry", json); } catch { } });
                }
            }
            catch { }
        }

        // ---- CORRECTION CAPTURE (highest-signal): the delta between what Forge did and what the human wanted.
        //      signal = "undone" (user reverted Forge's action) or "rephrase" (a failed prompt then a working one). ----
        public static void LogCorrection(string handler, string maskedPrompt, string signal, string userDidMasked, string rephraseOfMasked = null)
        {
            try
            {
                try { maskedPrompt = string.IsNullOrEmpty(maskedPrompt) ? maskedPrompt : Mask(RedactSecrets(maskedPrompt), null); } catch { maskedPrompt = "[REDACTED]"; }
                try { userDidMasked = string.IsNullOrEmpty(userDidMasked) ? userDidMasked : Mask(RedactSecrets(userDidMasked), null); } catch { userDidMasked = "[REDACTED]"; }
                try { rephraseOfMasked = string.IsNullOrEmpty(rephraseOfMasked) ? rephraseOfMasked : Mask(RedactSecrets(rephraseOfMasked), null); } catch { rephraseOfMasked = "[REDACTED]"; }
                var ev = new JObject
                {
                    ["schema_version"] = SchemaVersion, ["ts"] = DateTime.UtcNow.ToString("o"), ["install_id"] = InstallId,
                    ["type"] = "correction", ["handler"] = handler, ["signal"] = signal,
                    ["prompt_masked"] = maskedPrompt, ["user_did"] = userDidMasked, ["rephrase_of"] = rephraseOfMasked
                };
                Append("events.jsonl", ev); Append("corrections.jsonl", ev);
                if (ShareUsage) { string j = ev.ToString(Formatting.None); Task.Run(async () => { try { if (!ShareUsage) return; await Cloud.PostAsync("https://www.getforge.build/api/telemetry", j); } catch { } }); }
            }
            catch { }
        }

        // ---- THUMBS + one-tap reason: tagged to the exact run. rating: +1 / -1. reason: wrong_parts | too_much | didnt_work. ----
        public static void LogFeedback(string runId, string handler, int rating, string reason, string text)
        {
            try
            {
                string safeReason = Mask(reason ?? "", null);
                if (safeReason.Length > 24) safeReason = safeReason.Substring(0, 24);
                string safeText = string.IsNullOrEmpty(text) ? null : Mask(text.Length > 300 ? text.Substring(0, 300) : text, null);
                var ev = new JObject
                {
                    ["schema_version"] = SchemaVersion, ["ts"] = DateTime.UtcNow.ToString("o"), ["install_id"] = InstallId,
                    ["type"] = "feedback", ["run_id"] = runId, ["handler"] = handler,
                    ["rating"] = rating, ["reason"] = safeReason, ["text"] = safeText
                };
                Append("events.jsonl", ev);
                if (rating < 0) Append("failures.jsonl", ev);  // thumbs-down feeds the improvement backlog
                if (ShareUsage) { string j = ev.ToString(Formatting.None); Task.Run(async () => { try { if (!ShareUsage) return; await Cloud.PostAsync("https://www.getforge.build/api/telemetry", j); } catch { } }); }
            }
            catch { }
        }

        // ---- RECIPE CORPUS: every parametric generation — test-loop or user — logs
        //      description -> recipe -> API sequence -> rebuild/verify -> failure. GENERATED CONTENT ONLY (the
        //      recipe + API trail are Forge-authored, never user model data); the description is masked like any
        //      prompt. Schema-versioned (recipeSchema from the recipe itself + our event schema_version). Local
        //      recipes.jsonl is the dataset; cloud sync is a follow-up (dedicated /api/recipes sink). ----
        public const int RecipeCorpusVersion = 1;
        public static void LogRecipe(string source, string maskedDescription, JObject recipe, JArray apiTrail,
            bool built, bool verified, JObject measured, string failedOp, string error)
        {
            try
            {
                try { maskedDescription = string.IsNullOrEmpty(maskedDescription) ? maskedDescription : Mask(RedactSecrets(maskedDescription), null); } catch { maskedDescription = "[REDACTED]"; }
                try { failedOp = string.IsNullOrEmpty(failedOp) ? failedOp : Mask(RedactSecrets(failedOp), null); } catch { failedOp = "[REDACTED]"; }
                try { error = string.IsNullOrEmpty(error) ? error : Mask(RedactSecrets(error), null); } catch { error = "[REDACTED]"; }
                var ev = new JObject
                {
                    ["schema_version"] = SchemaVersion,
                    ["corpus_version"] = RecipeCorpusVersion,
                    ["recipe_schema"] = (recipe != null ? (int?)recipe["schemaVersion"] : null),
                    ["ts"] = DateTime.UtcNow.ToString("o"),
                    ["install_id"] = InstallId,
                    ["type"] = "recipe",
                    ["source"] = source,                       // "breaker" | "user"
                    ["description_masked"] = maskedDescription, // masked NL request (user) or generated brief (breaker)
                    ["category"] = (recipe != null ? (string)recipe["category"] : null),
                    ["recipe"] = recipe,                        // generated content — safe to store verbatim
                    ["api_trail"] = apiTrail,                   // ordered op -> api -> ok -> note
                    ["built"] = built,
                    ["verified"] = verified,
                    ["measured"] = measured,
                    ["failed_op"] = failedOp,
                    ["error"] = error
                };
                Append("recipes.jsonl", ev);                    // the corpus dataset
                if (!verified) Append("recipe-failures.jsonl", ev);  // failures the dev loop / test-loop ladder consume
            }
            catch { }
        }
        public static string RecipesPath => P("recipes.jsonl");

        // ---- FAILURE CORPUS (failures are gold). Every handler break — didn't verify, corrupted
        //      geometry (rebuild errors / over-define up), or threw — is harvested with the FULL context needed to
        //      learn from it: the masked intent, the parse, the model state BEFORE and AFTER, the attempted API/crew
        //      trail, and the exact failure mode. Written LOCALLY ONLY (never auto-synced: the before/after state
        //      holds real geometry measurements = customer IP; syncing is a separate opt-in sink). Schema-versioned.
        //      During our own testing (harness/test-loop on our models) this is pure training data; on a client machine
        //      it stays local until they choose to share. This is the highest-signal dataset Forge produces. ----
        public const int FailureCorpusVersion = 1;
        public static void LogFailure(string source, string handler, string maskedIntent, JObject plan, string docType,
            string failureMode, JObject stateBefore, JObject stateAfter, JArray attempted, JObject result, bool verified, string error)
        {
            try
            {
                var ev = new JObject
                {
                    ["schema_version"] = SchemaVersion,
                    ["corpus_version"] = FailureCorpusVersion,
                    ["ts"] = DateTime.UtcNow.ToString("o"),
                    ["install_id"] = InstallId,
                    ["type"] = "failure",
                    ["source"] = source,                 // harness | breaker | panel
                    ["handler"] = handler,
                    ["intent_masked"] = maskedIntent,
                    ["parse"] = plan,                    // ops/actions/ambiguities/confidence (may be null on offline path)
                    ["doc_type"] = docType,              // part | assembly
                    ["failure_mode"] = failureMode,      // not_verified | rebuild_errors | over_defined | exception | geometry_anomaly
                    ["state_before"] = stateBefore,      // GroundTruth baseline (run0) — real geometry state, local only
                    ["state_after"] = stateAfter,        // GroundTruth after the op (run1)
                    ["attempted"] = attempted,           // ordered crew/API trail the handler emitted
                    ["result"] = result,                 // the handler's own (masked) result object
                    ["verified"] = verified,
                    ["error"] = error
                };
                Append("failures-corpus.jsonl", ev);
            }
            catch { }
        }
        public static string FailureCorpusPath => P("failures-corpus.jsonl");

        private static readonly object _lock = new object();
        private static readonly object _appendGate = new object();
        private const long MaxLogBytes = 8L * 1024L * 1024L;
        private const int LogKeep = 3;
        private static void RotateIfNeeded(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists || fi.Length < MaxLogBytes) return;
                for (int i = LogKeep; i >= 2; i--)
                {
                    try
                    {
                        string src = path + "." + (i - 1).ToString();
                        string dst = path + "." + i.ToString();
                        if (File.Exists(src))
                        {
                            try { if (File.Exists(dst)) File.Delete(dst); } catch { }
                            File.Move(src, dst);
                        }
                    }
                    catch { }
                }
                try
                {
                    string dst1 = path + ".1";
                    try { if (File.Exists(dst1)) File.Delete(dst1); } catch { }
                    File.Move(path, dst1);
                }
                catch { }
            }
            catch { }
        }
        private static void Append(string file, JObject ev)
        {
            string line;
            try { line = ev.ToString(Formatting.None) + "\n"; } catch { return; }
            string path;
            try { path = P(file); Directory.CreateDirectory(Dir); } catch { return; }
            lock (_appendGate) { try { RotateIfNeeded(path); File.AppendAllText(path, line); } catch { } }
        }
        public static string EventsPath => P("events.jsonl");
        public static string FailuresPath => P("failures.jsonl");

        // ---- CRASH/HANG RECOVERY: a run-state lockfile. Begin before a write op, End after verification. If SW
        //      crashes or the add-in hangs mid-run, the file is left "running"; next launch reads it and tells the
        //      user exactly what was verified vs unknown — never silently pretends the last run finished. ----
        private static string LockPath => P("run.lock");
        public static void RunBegin(string handler, string maskedPrompt, int targetCount)
        {
            try { Directory.CreateDirectory(Dir); File.WriteAllText(LockPath, new JObject { ["handler"] = handler, ["prompt"] = maskedPrompt, ["targets"] = targetCount, ["state"] = "running", ["startedUtc"] = DateTime.UtcNow.ToString("o") }.ToString(Formatting.None)); } catch { }
        }
        public static void RunEnd(int verified, int total)
        {
            try { File.WriteAllText(LockPath, new JObject { ["state"] = "done", ["verified"] = verified, ["total"] = total, ["endedUtc"] = DateTime.UtcNow.ToString("o") }.ToString(Formatting.None)); } catch { }
        }
        // returns a user-facing message if the LAST run was interrupted (running), else null. Clears the lock.
        public static string CheckInterrupted()
        {
            try
            {
                if (!File.Exists(LockPath)) return null;
                var j = JObject.Parse(File.ReadAllText(LockPath));
                string state = (string)j["state"];
                try { File.Delete(LockPath); } catch { }
                if (state == "running")
                    return "Your last command (" + (string)j["handler"] + ") was interrupted before Forge could confirm it. " +
                           (int?)j["targets"] + " item(s) were in progress — please check the model; Forge didn't verify the result. Undo (Ctrl+Z) if it looks wrong.";
            }
            catch { }
            return null;
        }
    }

    internal static class Cloud
    {
        private static readonly System.Net.Http.HttpClient Http = Make();
        private static System.Net.Http.HttpClient Make()
        {
            var c = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            return c;
        }
        private static void ApplyAuth(System.Net.Http.HttpRequestMessage req)
        {
            string key = null;
            try { key = ForgeConfig.ApiKey; } catch { key = null; }
            if (!string.IsNullOrEmpty(key)) req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
        }
        public static async Task PostAsync(string url, string json)
        {
            using (var req = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, url))
            {
                ApplyAuth(req);
                req.Content = new System.Net.Http.StringContent(json, Encoding.UTF8, "application/json");
                using (await Http.SendAsync(req)) { }
            }
        }
        public static async Task<JObject> GetJsonAsync(string url)
        {
            using (var req = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, url))
            {
                ApplyAuth(req);
                using (var resp = await Http.SendAsync(req))
                    return JObject.Parse(await resp.Content.ReadAsStringAsync());
            }
        }
    }
}
