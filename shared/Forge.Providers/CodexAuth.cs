using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace Forge.Providers
{
    /// <summary>
    /// ChatGPT Plus/Pro (Codex) OAuth for Forge — parity with Kilo's Codex implementation
    /// (packages/opencode/src/plugin/openai/codex.ts + kilocode/provider/codex-refresh.ts).
    ///
    /// Flow: OAuth 2.0 PKCE against https://auth.openai.com (client_id
    /// app_EMoamEEZ73f0CkXaXp7hrann, scope "openid profile email offline_access"),
    /// browser callback on localhost or the headless device flow. Tokens are stored
    /// DPAPI-encrypted via KeyStore under slug "codex" as
    /// {"access","refresh","expires","accountId"}. Transport: the Codex Responses
    /// endpoint https://chatgpt.com/backend-api/codex/responses with
    /// "Authorization: Bearer &lt;access&gt;" + "ChatGPT-Account-Id" (parity with Kilo's
    /// fetch rewrite of /v1/responses and /chat/completions to that endpoint).
    /// Never throws except ProviderException; never logs secrets.
    /// </summary>
    public static class CodexAuth
    {
        public const string ClientId = "app_EMoamEEZ73f0CkXaXp7hrann";
        public const string Issuer = "https://auth.openai.com";
        public const string CodexEndpoint = "https://chatgpt.com/backend-api/codex/responses";
        public const string CodexBaseUrl = "https://chatgpt.com/backend-api/codex";
        public const int OAuthPort = 1455;
        private const string StoreSlug = "codex";
        private const string Scope = "openid profile email offline_access";
        private static readonly TimeSpan RefreshSkew = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Parity allow-list (Kilo ALLOWED_MODELS + gpt-5.5/5.4 flagships). No /models
        /// endpoint exists on the Codex backend, so the picker serves this static list.</summary>
        public static readonly string[] AllowedModels = {
            "gpt-5.5",
            "gpt-5.3-codex-spark",
            "gpt-5.4",
            "gpt-5.4-mini",
            "gpt-5.1-codex",
            "gpt-5.1-codex-max",
            "gpt-5.1-codex-mini",
            "gpt-5.2-codex",
        };

        private static readonly HttpClient Http = CreateClient();

        private static HttpClient CreateClient()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
            return new HttpClient { Timeout = HttpTimeout };
        }

        public static bool IsCodexUrl(string baseUrl)
        {
            try
            {
                string u = (baseUrl ?? "").Trim().ToLowerInvariant();
                return u.Contains("chatgpt.com/backend-api/codex");
            }
            catch { return false; }
        }

        public sealed class Tokens
        {
            public string Access;
            public string Refresh;
            public long Expires; // unix ms, like Kilo (Date.now())
            public string AccountId;
        }

        public static long NowMs()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        }

        private static Tokens Load()
        {
            try
            {
                string raw = KeyStore.Load(StoreSlug);
                if (string.IsNullOrWhiteSpace(raw)) return null;
                var j = JObject.Parse(raw);
                var t = new Tokens
                {
                    Access = (string)j["access"],
                    Refresh = (string)j["refresh"],
                    AccountId = (string)j["accountId"],
                };
                try { t.Expires = (long)(j["expires"] ?? 0); } catch { t.Expires = 0; }
                if (string.IsNullOrWhiteSpace(t.Refresh)) return null;
                return t;
            }
            catch { return null; }
        }

        private static void Save(Tokens t)
        {
            var j = new JObject
            {
                ["access"] = t.Access ?? "",
                ["refresh"] = t.Refresh ?? "",
                ["expires"] = t.Expires,
                ["accountId"] = t.AccountId,
            };
            KeyStore.Save(StoreSlug, j.ToString(Newtonsoft.Json.Formatting.None));
        }

        public static void Clear()
        {
            try { KeyStore.Delete(StoreSlug); } catch { }
        }

        public static bool IsSignedIn()
        {
            try { return Load() != null; } catch { return false; }
        }

        public static string GetAccountId()
        {
            try { return Load() != null ? Load().AccountId : null; }
            catch { return null; }
        }

        /// <summary>Valid access token, refreshing synchronously when expired (60s skew).
        /// Throws ProviderException with sign-in guidance when refresh fails.</summary>
        public static string GetAccessToken()
        {
            Tokens t = Load();
            if (t == null) throw NotSignedIn();
            if (!string.IsNullOrWhiteSpace(t.Access) && t.Expires > NowMs() + (long)RefreshSkew.TotalMilliseconds)
                return t.Access;
            Tokens fresh = RefreshBlocking(t.Refresh);
            Save(fresh);
            // Keep the in-memory copy consistent for concurrent callers.
            t.Access = fresh.Access; t.Refresh = fresh.Refresh; t.Expires = fresh.Expires; t.AccountId = fresh.AccountId;
            return fresh.Access;
        }

        public static ProviderException NotSignedIn()
        {
            return new ProviderException("Not signed in with ChatGPT — use Settings → Sign in with ChatGPT (Plus/Pro subscription), then resend.");
        }

        public static ProviderException Expired()
        {
            return new ProviderException("Your ChatGPT sign-in expired or was revoked — Sign in with ChatGPT again to continue using Codex models.");
        }

        private static Tokens RefreshBlocking(string refreshToken)
        {
            try
            {
                return RefreshAsync(refreshToken, CancellationToken.None).ConfigureAwait(false).GetAwaiter().GetResult();
            }
            catch (ProviderException) { throw; }
            catch (Exception ex) { throw new ProviderException("ChatGPT token refresh failed (" + Trunc(ex.Message) + ") — check the connection, then resend; if it repeats, sign in again.", ex); }
        }

        public static async Task<Tokens> RefreshAsync(string refreshToken, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(refreshToken)) throw Expired();
            string body = "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(refreshToken)
                + "&client_id=" + Uri.EscapeDataString(ClientId);
            using (var req = new HttpRequestMessage(HttpMethod.Post, Issuer + "/oauth/token"))
            {
                req.Content = new StringContent(body, Encoding.UTF8, "application/x-www-form-urlencoded");
                req.Headers.TryAddWithoutValidation("User-Agent", "Forge/1.0 (+SolidWorks add-in)");
                HttpResponseMessage resp;
                try { resp = await Http.SendAsync(req, ct).ConfigureAwait(false); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { throw new ProviderException("ChatGPT token refresh failed (" + Trunc(ex.Message) + ") — check the connection, then resend.", ex); }
                using (resp)
                {
                    string text = "";
                    try { text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); } catch { }
                    if ((int)resp.StatusCode == 401) throw Expired();
                    if (!resp.IsSuccessStatusCode)
                        throw new ProviderException("ChatGPT token refresh failed (HTTP " + (int)resp.StatusCode + ") — sign in again if it repeats.");
                    return ParseTokenResponse(text);
                }
            }
        }

        private static Tokens ParseTokenResponse(string text)
        {
            try
            {
                var j = JObject.Parse(text ?? "{}");
                var t = new Tokens
                {
                    Access = (string)j["access_token"],
                    Refresh = (string)j["refresh_token"],
                };
                long expiresIn = 3600;
                try { expiresIn = (long)(j["expires_in"] ?? 3600); } catch { }
                t.Expires = NowMs() + expiresIn * 1000;
                try { t.AccountId = ExtractAccountId((string)j["id_token"]) ?? ExtractAccountId(t.Access); } catch { }
                if (string.IsNullOrWhiteSpace(t.Access) || string.IsNullOrWhiteSpace(t.Refresh))
                    throw new ProviderException("ChatGPT sign-in returned an incomplete token set — try signing in again.");
                return t;
            }
            catch (ProviderException) { throw; }
            catch (Exception ex) { throw new ProviderException("ChatGPT sign-in response was unreadable (" + Trunc(ex.Message) + ") — try again.", ex); }
        }

        /// <summary>chatgpt_account_id claim (parity with Kilo extractAccountId).</summary>
        public static string ExtractAccountId(string jwt)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(jwt)) return null;
                string[] parts = jwt.Split('.');
                if (parts.Length < 2) return null;
                string payload = parts[1].Replace('-', '+').Replace('_', '/');
                int pad = payload.Length % 4;
                if (pad == 1) return null;
                if (pad > 0) payload += new string('=', 4 - pad);
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
                var j = JObject.Parse(json);
                string id = (string)j["chatgpt_account_id"];
                if (!string.IsNullOrWhiteSpace(id)) return id;
                var nested = j["https://api.openai.com/auth"] as JObject;
                if (nested != null)
                {
                    id = (string)nested["chatgpt_account_id"];
                    if (!string.IsNullOrWhiteSpace(id)) return id;
                }
                var orgs = j["organizations"] as JArray;
                if (orgs != null && orgs.Count > 0)
                {
                    id = (string)((orgs[0] as JObject) ?? new JObject())["id"];
                    if (!string.IsNullOrWhiteSpace(id)) return id;
                }
                return null;
            }
            catch { return null; }
        }

        public sealed class Pkce
        {
            public string Verifier;
            public string Challenge;
        }

        public static Pkce GeneratePkce()
        {
            char[] alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~".ToCharArray();
            byte[] rnd = new byte[43];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(rnd);
            var sb = new StringBuilder(43);
            for (int i = 0; i < rnd.Length; i++) sb.Append(alphabet[rnd[i] % alphabet.Length]);
            string verifier = sb.ToString();
            string challenge;
            using (var sha = SHA256.Create())
                challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            return new Pkce { Verifier = verifier, Challenge = challenge };
        }

        private static string Base64Url(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        public static string NewState()
        {
            byte[] rnd = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(rnd);
            return Base64Url(rnd);
        }

        public static string BuildAuthorizeUrl(string redirectUri, Pkce pkce, string state)
        {
            var q = new StringBuilder();
            q.Append("response_type=code");
            q.Append("&client_id=").Append(Uri.EscapeDataString(ClientId));
            q.Append("&redirect_uri=").Append(Uri.EscapeDataString(redirectUri));
            q.Append("&scope=").Append(Uri.EscapeDataString(Scope));
            q.Append("&code_challenge=").Append(Uri.EscapeDataString(pkce.Challenge));
            q.Append("&code_challenge_method=S256");
            q.Append("&id_token_add_organizations=true");
            q.Append("&codex_cli_simplified_flow=true");
            q.Append("&state=").Append(Uri.EscapeDataString(state));
            q.Append("&originator=forge");
            return Issuer + "/oauth/authorize?" + q.ToString();
        }

        public static async Task<Tokens> ExchangeCodeAsync(string code, string redirectUri, string verifier, CancellationToken ct)
        {
            string body = "grant_type=authorization_code&code=" + Uri.EscapeDataString(code)
                + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                + "&client_id=" + Uri.EscapeDataString(ClientId)
                + "&code_verifier=" + Uri.EscapeDataString(verifier);
            using (var req = new HttpRequestMessage(HttpMethod.Post, Issuer + "/oauth/token"))
            {
                req.Content = new StringContent(body, Encoding.UTF8, "application/x-www-form-urlencoded");
                HttpResponseMessage resp;
                try { resp = await Http.SendAsync(req, ct).ConfigureAwait(false); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { throw new ProviderException("ChatGPT sign-in failed (" + Trunc(ex.Message) + ") — check the connection, then try again.", ex); }
                using (resp)
                {
                    string text = "";
                    try { text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); } catch { }
                    if (!resp.IsSuccessStatusCode)
                        throw new ProviderException("ChatGPT sign-in failed (HTTP " + (int)resp.StatusCode + ") — the code may have expired; start over from Sign in with ChatGPT.");
                    Tokens t = ParseTokenResponse(text);
                    Save(t);
                    return t;
                }
            }
        }

        public sealed class DeviceStart
        {
            public string DeviceAuthId;
            public string UserCode;
            public string VerifyUrl;
            public int IntervalSeconds;
        }

        public static async Task<DeviceStart> DeviceFlowStartAsync(CancellationToken ct)
        {
            var payload = new JObject { ["client_id"] = ClientId };
            using (var req = new HttpRequestMessage(HttpMethod.Post, Issuer + "/api/accounts/deviceauth/usercode"))
            {
                req.Content = new StringContent(payload.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json");
                req.Headers.TryAddWithoutValidation("User-Agent", "Forge/1.0 (+SolidWorks add-in)");
                HttpResponseMessage resp;
                try { resp = await Http.SendAsync(req, ct).ConfigureAwait(false); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { throw new ProviderException("ChatGPT device sign-in failed to start (" + Trunc(ex.Message) + ") — check the connection, then try again.", ex); }
                using (resp)
                {
                    string text = "";
                    try { text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); } catch { }
                    if (!resp.IsSuccessStatusCode)
                        throw new ProviderException("ChatGPT device sign-in failed to start (HTTP " + (int)resp.StatusCode + ") — try again.");
                    try
                    {
                        var j = JObject.Parse(text);
                        int interval = 5;
                        try { interval = Math.Max(int.Parse((string)j["interval"] ?? "5"), 1); } catch { interval = 5; }
                        return new DeviceStart
                        {
                            DeviceAuthId = (string)j["device_auth_id"],
                            UserCode = (string)j["user_code"],
                            VerifyUrl = Issuer + "/codex/device",
                            IntervalSeconds = interval,
                        };
                    }
                    catch (ProviderException) { throw; }
                    catch (Exception ex) { throw new ProviderException("ChatGPT device sign-in response was unreadable (" + Trunc(ex.Message) + ") — try again.", ex); }
                }
            }
        }

        public static async Task<Tokens> DeviceFlowPollAsync(DeviceStart start, CancellationToken ct)
        {
            if (start == null || string.IsNullOrWhiteSpace(start.DeviceAuthId) || string.IsNullOrWhiteSpace(start.UserCode))
                throw new ProviderException("ChatGPT device sign-in was not started — start over from Sign in with ChatGPT.");
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var payload = new JObject { ["device_auth_id"] = start.DeviceAuthId, ["user_code"] = start.UserCode };
                using (var req = new HttpRequestMessage(HttpMethod.Post, Issuer + "/api/accounts/deviceauth/token"))
                {
                    req.Content = new StringContent(payload.ToString(Newtonsoft.Json.Formatting.None), Encoding.UTF8, "application/json");
                    req.Headers.TryAddWithoutValidation("User-Agent", "Forge/1.0 (+SolidWorks add-in)");
                    HttpResponseMessage resp;
                    try { resp = await Http.SendAsync(req, ct).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                    catch (Exception ex) { throw new ProviderException("ChatGPT device sign-in polling failed (" + Trunc(ex.Message) + ") — check the connection; your code stays valid for a few minutes.", ex); }
                    using (resp)
                    {
                        string text = "";
                        try { text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); } catch { }
                        if (resp.IsSuccessStatusCode)
                        {
                            try
                            {
                                var j = JObject.Parse(text);
                                string authCode = (string)j["authorization_code"];
                                string verifier = (string)j["code_verifier"];
                                if (string.IsNullOrWhiteSpace(authCode) || string.IsNullOrWhiteSpace(verifier))
                                    throw new ProviderException("ChatGPT device sign-in returned an incomplete approval — try again.");
                                string redirectUri = "http://localhost:" + OAuthPort + "/auth/callback";
                                Tokens t = await ExchangeCodeAsync(authCode, redirectUri, verifier, ct).ConfigureAwait(false);
                                return t;
                            }
                            catch (ProviderException) { throw; }
                            catch (Exception ex) { throw new ProviderException("ChatGPT device sign-in approval was unreadable (" + Trunc(ex.Message) + ") — try again.", ex); }
                        }
                    }
                }
                try { await Task.Delay(TimeSpan.FromSeconds(Math.Max(start.IntervalSeconds, 1)), ct).ConfigureAwait(false); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
            }
        }

        // ---- Dynamic Codex roster (models.dev, Kilo-rule filtered) ----
        //
        // The Codex backend exposes no /models endpoint, so Kilo filters its bundled
        // catalog (ALLOWED allow-list + "gpt major>5 or 5.minor>4, minus pro/5.6") and
        // Forges uses the same rule against the live models.dev catalog (the source of
        // Kilo's bundled catalog). Baked ALLOWED ids always stay (several codex-suffixed
        // ids exist only on the Codex endpoint, not in the public catalog). Fetches are
        // cached 24h at %APPDATA%\Forge\codex-models.json; any failure falls back to
        // the baked list. Never throws; never logs secrets.
        public const string ModelsDevUrl = "https://models.dev/api.json";
        private static readonly TimeSpan CatalogTtl = TimeSpan.FromHours(24);
        private static readonly TimeSpan CatalogTimeout = TimeSpan.FromSeconds(25);
        private const int CatalogMaxChars = 32 * 1024 * 1024;
        private static readonly object CatalogGate = new object();
        private static List<string> CatalogAdmitted; // alpha-sorted catalog admissions (no baked ids)
        private static DateTime CatalogUtc = DateTime.MinValue;
        private static Dictionary<string, Tuple<int, int>> CatalogWindows =
            new Dictionary<string, Tuple<int, int>>(StringComparer.OrdinalIgnoreCase)
            {
                { "gpt-5.5", Tuple.Create(400000, 128000) }, // Kilo catalog override for Codex
            };

        /// <summary>Copy of the known per-model (context, output) windows (lowercase ids).</summary>
        public static Dictionary<string, Tuple<int, int>> GetKnownWindows()
        {
            lock (CatalogGate)
                return new Dictionary<string, Tuple<int, int>>(CatalogWindows, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Kilo's Codex filter ported to a models.dev entry: baked ALLOWED ids always pass;
        /// otherwise "gpt major&gt;5 or 5.minor&gt;4", minus gpt-5.5-pro/gpt-5.6, chat type only,
        /// and never deprecated (freshness deviation from Kilo, which does not check status —
        /// deprecated entries are retired or retiring on the endpoint).
        /// </summary>
        public static bool IsCatalogModelAllowed(JObject entry)
        {
            try
            {
                if (entry == null) return false;
                string id = ((string)entry["id"] ?? "").Trim();
                if (id.Length == 0) return false;
                if (Array.IndexOf(AllowedModels, id) >= 0) return true;
                if (id == "gpt-5.5-pro" || id == "gpt-5.6") return false;
                string type = ((string)entry["type"] ?? "").Trim();
                if (type.Length > 0 && !type.Equals("chat", StringComparison.OrdinalIgnoreCase)) return false;
                string status = ((string)entry["status"] ?? "").Trim();
                if (status.Equals("deprecated", StringComparison.OrdinalIgnoreCase)) return false;
                var m = Regex.Match(id, @"^gpt-(\d+)(?:\.(\d+))?");
                if (!m.Success) return false;
                int major, minor = 0;
                if (!int.TryParse(m.Groups[1].Value, out major)) return false;
                if (m.Groups[2].Success && !int.TryParse(m.Groups[2].Value, out minor)) minor = 0;
                return major > 5 || (major == 5 && minor > 4);
            }
            catch { return false; }
        }

        /// <summary>Baked allow-list first, then live catalog admissions (alpha). Never throws.</summary>
        public static List<string> GetMergedModelIds()
        {
            var ids = new List<string>(AllowedModels);
            var seen = new HashSet<string>(ids, StringComparer.OrdinalIgnoreCase);
            List<string> admitted = null;
            lock (CatalogGate) { if (CatalogAdmitted != null) admitted = new List<string>(CatalogAdmitted); }
            if (admitted != null)
            {
                foreach (string id in admitted)
                {
                    if (!seen.Contains(id)) { ids.Add(id); seen.Add(id); }
                }
            }
            return ids;
        }

        /// <summary>Current roster: memory (fresh) → file cache (fresh) → network → file (stale) → baked.</summary>
        public static async Task<List<string>> GetCodexModelIdsAsync(CancellationToken ct)
        {
            try
            {
                lock (CatalogGate)
                {
                    if (CatalogAdmitted != null && (DateTime.UtcNow - CatalogUtc) < CatalogTtl)
                        return GetMergedModelIds();
                }
                Dictionary<string, Tuple<int, int>> fileWindows;
                DateTime fileUtc;
                List<string> fileIds = ReadCatalogCache(out fileWindows, out fileUtc);
                if (fileIds != null && (DateTime.UtcNow - fileUtc) < CatalogTtl)
                {
                    lock (CatalogGate)
                    {
                        CatalogAdmitted = fileIds;
                        CatalogUtc = fileUtc;
                        MergeWindows(fileWindows);
                    }
                    return GetMergedModelIds();
                }
                List<string> netIds;
                Dictionary<string, Tuple<int, int>> netWindows;
                if (await RefreshCatalogAsync(ct).ConfigureAwait(false))
                {
                    lock (CatalogGate) { netIds = new List<string>(CatalogAdmitted); netWindows = new Dictionary<string, Tuple<int, int>>(CatalogWindows, StringComparer.OrdinalIgnoreCase); }
                    return GetMergedModelIds();
                }
                if (fileIds != null)
                {
                    lock (CatalogGate)
                    {
                        CatalogAdmitted = fileIds;
                        CatalogUtc = fileUtc;
                        MergeWindows(fileWindows);
                    }
                    return GetMergedModelIds();
                }
            }
            catch { }
            return GetMergedModelIds();
        }

        private static void MergeWindows(Dictionary<string, Tuple<int, int>> extra)
        {
            if (extra == null) return;
            foreach (var kv in extra)
            {
                if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null || kv.Value.Item1 <= 0) continue;
                // Kilo's gpt-5.5 Codex override (400k/128k) always beats the catalog's API window.
                if (kv.Key.Equals("gpt-5.5", StringComparison.OrdinalIgnoreCase)) continue;
                CatalogWindows[kv.Key.ToLowerInvariant()] = kv.Value;
            }
        }

        private static string CatalogCachePath()
        {
            try
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Forge", "codex-models.json");
            }
            catch { return null; }
        }

        private static List<string> ReadCatalogCache(out Dictionary<string, Tuple<int, int>> windows, out DateTime utc)
        {
            windows = null;
            utc = DateTime.MinValue;
            try
            {
                string path = CatalogCachePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;
                var root = JObject.Parse(File.ReadAllText(path));
                DateTime f;
                if (!DateTime.TryParse((string)root["fetchedUtc"], out f)) return null;
                var models = root["models"] as JObject;
                if (models == null) return null;
                var ids = new List<string>();
                var wins = new Dictionary<string, Tuple<int, int>>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in models.Properties())
                {
                    string id = (prop.Value as JObject) != null ? (string)(prop.Value as JObject)["id"] : prop.Name;
                    if (string.IsNullOrWhiteSpace(id)) id = prop.Name;
                    id = id.Trim();
                    if (id.Length == 0) continue;
                    ids.Add(id);
                    try
                    {
                        var e = prop.Value as JObject;
                        if (e != null)
                        {
                            int ctx = 0, outp = 0;
                            try { ctx = (int)(e["context"] ?? 0); } catch { ctx = 0; }
                            try { outp = (int)(e["output"] ?? 0); } catch { outp = 0; }
                            if (ctx > 0) wins[id.ToLowerInvariant()] = Tuple.Create(ctx, outp);
                        }
                    }
                    catch { }
                }
                if (ids.Count == 0) return null;
                ids.Sort(StringComparer.OrdinalIgnoreCase);
                windows = wins;
                utc = f.ToUniversalTime();
                return ids;
            }
            catch { windows = null; utc = DateTime.MinValue; return null; }
        }

        private static void WriteCatalogCache(List<string> ids, Dictionary<string, Tuple<int, int>> windows)
        {
            try
            {
                string path = CatalogCachePath();
                if (string.IsNullOrWhiteSpace(path) || ids == null || ids.Count == 0) return;
                try { Directory.CreateDirectory(Path.GetDirectoryName(path)); } catch { }
                var models = new JObject();
                foreach (string id in ids)
                {
                    Tuple<int, int> w;
                    if (windows != null && windows.TryGetValue(id.ToLowerInvariant(), out w) && w != null && w.Item1 > 0)
                        models[id] = new JObject { ["id"] = id, ["context"] = w.Item1, ["output"] = w.Item2 };
                    else
                        models[id] = new JObject { ["id"] = id };
                }
                var root = new JObject
                {
                    ["fetchedUtc"] = DateTime.UtcNow.ToString("o"),
                    ["models"] = models,
                };
                File.WriteAllText(path, root.ToString(Newtonsoft.Json.Formatting.None));
            }
            catch { }
        }

        /// <summary>Returns true when the catalog (memory + file) was refreshed from the network.</summary>
        private static async Task<bool> RefreshCatalogAsync(CancellationToken ct)
        {
            JObject root = null;
            try
            {
                using (var cts = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    cts.CancelAfter(CatalogTimeout);
                    using (var req = new HttpRequestMessage(HttpMethod.Get, ModelsDevUrl))
                    {
                        req.Headers.TryAddWithoutValidation("User-Agent", "Forge/1.0 (+SolidWorks add-in)");
                        using (var resp = await Http.SendAsync(req, cts.Token).ConfigureAwait(false))
                        {
                            if (!resp.IsSuccessStatusCode) return false;
                            string text;
                            try { text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); }
                            catch { return false; }
                            if (string.IsNullOrWhiteSpace(text) || text.Length > CatalogMaxChars) return false;
                            try { root = JObject.Parse(text); }
                            catch { return false; }
                        }
                    }
                }
            }
            catch { return false; }
            try
            {
                var openai = root["openai"] as JObject;
                var models = openai != null ? openai["models"] as JObject : null;
                if (models == null) return false;
                var ids = new List<string>();
                var wins = new Dictionary<string, Tuple<int, int>>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in models.Properties())
                {
                    var entry = prop.Value as JObject;
                    if (entry == null) continue;
                    if (string.IsNullOrWhiteSpace((string)entry["id"])) entry["id"] = prop.Name;
                    if (!IsCatalogModelAllowed(entry)) continue;
                    string id = ((string)entry["id"]).Trim();
                    ids.Add(id);
                    try
                    {
                        var lim = entry["limit"] as JObject;
                        int ctx = 0, outp = 0;
                        if (lim != null)
                        {
                            try { ctx = (int)(lim["context"] ?? 0); } catch { ctx = 0; }
                            try { outp = (int)(lim["output"] ?? 0); } catch { outp = 0; }
                        }
                        if (ctx > 0) wins[id.ToLowerInvariant()] = Tuple.Create(ctx, outp);
                    }
                    catch { }
                }
                if (ids.Count == 0) return false;
                ids.Sort(StringComparer.OrdinalIgnoreCase);
                lock (CatalogGate)
                {
                    CatalogAdmitted = ids;
                    CatalogUtc = DateTime.UtcNow;
                    MergeWindows(wins);
                }
                WriteCatalogCache(ids, wins);
                return true;
            }
            catch { return false; }
        }

        /// <summary>Localhost OAuth callback listener (parity: fixed Kilo port).
        /// Resolves with the authorization code (or null when cancelled/timed out).</summary>
        public static Task<string> WaitForCallbackAsync(int port, string expectedState, CancellationToken ct)
        {
            var tcs = new TaskCompletionSource<string>();
            HttpListener listener;
            try
            {
                listener = new HttpListener();
                listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
                listener.Start();
            }
            catch (Exception ex)
            {
                tcs.TrySetException(new ProviderException("Couldn't listen on localhost:" + port + " (" + Trunc(ex.Message) + ") — close the app holding the port (or reserve the URL once as administrator), then try again."));
                return tcs.Task;
            }
                ct.Register(() => { try { tcs.TrySetResult(null); } catch { } try { listener.Stop(); } catch { } });
                // Timeout guard: Kilo allows 5 minutes.
                Task.Delay(TimeSpan.FromMinutes(5), ct).ContinueWith(_ =>
                {
                    try { tcs.TrySetResult(null); } catch { }
                    try { listener.Stop(); } catch { }
                });
                Task.Run(async () =>
                {
                    try
                    {
                        while (!ct.IsCancellationRequested)
                        {
                            var ctx = await listener.GetContextAsync().ConfigureAwait(false);
                            try
                            {
                                string path = "";
                                string code = null, state = null, err = null;
                                try
                                {
                                    path = (ctx.Request.Url != null ? ctx.Request.Url.AbsolutePath : "") ?? "";
                                    code = ctx.Request.QueryString["code"];
                                    state = ctx.Request.QueryString["state"];
                                    err = ctx.Request.QueryString["error"];
                                }
                                catch { }
                                byte[] page;
                                if (!string.IsNullOrWhiteSpace(err))
                                {
                                    tcs.TrySetResult(null);
                                    page = Encoding.UTF8.GetBytes("<html><body><h1>ChatGPT sign-in failed</h1><p>" + WebUtility.HtmlEncode(err) + "</p><p>You can close this window and return to Forge.</p></body></html>");
                                }
                                else if (string.IsNullOrWhiteSpace(code) || !string.Equals(state, expectedState, StringComparison.Ordinal))
                                {
                                    page = Encoding.UTF8.GetBytes("<html><body><h1>ChatGPT sign-in failed</h1><p>Missing code or mismatched state. You can close this window and try again from Forge.</p></body></html>");
                                }
                                else
                                {
                                    tcs.TrySetResult(code);
                                    page = Encoding.UTF8.GetBytes("<html><body><h1>ChatGPT sign-in complete</h1><p>You can close this window and return to Forge.</p><script>setTimeout(function(){window.close()},2000)</script></body></html>");
                                }
                                try
                                {
                                    ctx.Response.StatusCode = 200;
                                    ctx.Response.ContentType = "text/html; charset=utf-8";
                                    ctx.Response.ContentLength64 = page.Length;
                                    await ctx.Response.OutputStream.WriteAsync(page, 0, page.Length).ConfigureAwait(false);
                                }
                                catch { }
                                try { ctx.Response.Close(); } catch { }
                                if (tcs.Task.IsCompleted) break;
                            }
                            catch { try { ctx.Response.Close(); } catch { } }
                        }
                    }
                    catch { try { tcs.TrySetResult(null); } catch { } }
                    finally { try { listener.Stop(); } catch { } }
                });
            return tcs.Task;
        }

        private static string Trunc(string s)
        {
            try
            {
                if (string.IsNullOrEmpty(s)) return "unexpected error";
                s = s.Trim();
                return s.Length <= 160 ? s : s.Substring(0, 160) + "…";
            }
            catch { return "unexpected error"; }
        }
    }
}
