using System;
using System.IO;
using Newtonsoft.Json.Linq;

namespace Forge.SolidWorks
{
    /// <summary>
    /// Resolution order for each setting: environment variable, then %APPDATA%\Forge\config.json, else empty.
    /// No secrets live in the source tree.
    /// </summary>
    public static class ForgeConfig
    {
        private const string ApiKeyEnv = "FORGE_MCP_API_KEY";
        private const string ModelPrimaryEnv = "FORGE_MODEL_PRIMARY";
        private const string ModelLightEnv = "FORGE_MODEL_LIGHT";

        private const string ForgeCloudSlug = "forge-cloud";

        private static JObject _json;
        private static string _lastMigrationError;
        public static string LastMigrationError
        {
            get
            {
                try { return _lastMigrationError ?? ""; }
                catch { return ""; }
            }
        }
        private static string ConfigPath()
        {
            try { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Forge", "config.json"); }
            catch { return null; }
        }
        private static JObject Json
        {
            get
            {
                if (_json != null) return _json;
                JObject j = null;
                try
                {
                    string p = ConfigPath();
                    if (p != null && File.Exists(p)) j = JObject.Parse(File.ReadAllText(p));
                }
                catch { }
                _json = j ?? new JObject();
                try { MigratePlaintextApiKey(); } catch { }
                return _json;
            }
        }

        public static string ApiKey
        {
            get
            {
                try
                {
                    string e = Env(ApiKeyEnv);
                    if (!string.IsNullOrWhiteSpace(e)) return e;
                    try
                    {
                        string k = Forge.Providers.KeyStore.Load(ForgeCloudSlug);
                        if (!string.IsNullOrWhiteSpace(k)) return k;
                    }
                    catch { }
                    return "";
                }
                catch { return ""; }
            }
        }
        public static string ModelPrimary => Env(ModelPrimaryEnv) ?? JsonValue("modelPrimary") ?? "";
        public static string ModelLight => Env(ModelLightEnv) ?? JsonValue("modelLight") ?? "";

        private static string Env(string name)
        {
            try { var v = Environment.GetEnvironmentVariable(name); return string.IsNullOrWhiteSpace(v) ? null : v; }
            catch { return null; }
        }

        private static string JsonValue(string key)
        {
            try { var v = Json[key]; return v == null ? null : v.ToString(); }
            catch { return null; }
        }

        public static void Invalidate()
        {
            try { _json = null; } catch { }
        }

        private static void MigratePlaintextApiKey()
        {
            try
            {
                if (_json == null) return;
                var raw = _json["apiKey"];
                if (raw == null) return;
                string plain = null;
                try { plain = raw.ToString(); } catch { return; }
                if (string.IsNullOrWhiteSpace(plain))
                {
                    JObject cleanedEmpty = null;
                    try { cleanedEmpty = (JObject)_json.DeepClone(); cleanedEmpty.Remove("apiKey"); }
                    catch { return; }
                    bool flushedEmpty = false;
                    try
                    {
                        string pe = ConfigPath();
                        if (pe == null) { try { _lastMigrationError = "config path unavailable"; } catch { } return; }
                        flushedEmpty = AtomicWriteJson(pe, cleanedEmpty);
                    }
                    catch { flushedEmpty = false; }
                    if (flushedEmpty)
                    {
                        try { _json.Remove("apiKey"); } catch { }
                        try { _lastMigrationError = null; } catch { }
                    }
                    else
                    {
                        try { _lastMigrationError = "config write failed; plaintext apiKey retained"; } catch { }
                    }
                    return;
                }
                bool stored = false;
                try
                {
                    string existing = Forge.Providers.KeyStore.Load(ForgeCloudSlug);
                    if (!string.IsNullOrWhiteSpace(existing)) stored = true;
                }
                catch { stored = false; }
                if (!stored)
                {
                    try { Forge.Providers.KeyStore.Save(ForgeCloudSlug, plain); }
                    catch { return; }
                    try
                    {
                        string check = Forge.Providers.KeyStore.Load(ForgeCloudSlug);
                        if (!string.Equals(check, plain, StringComparison.Ordinal)) return;
                    }
                    catch { return; }
                    stored = true;
                }
                if (stored)
                {
                    bool flushed = false;
                    try
                    {
                        string p = ConfigPath();
                        if (p == null) { try { _lastMigrationError = "config path unavailable"; } catch { } return; }
                        JObject cleaned = null;
                        try { cleaned = (JObject)_json.DeepClone(); cleaned.Remove("apiKey"); }
                        catch { return; }
                        flushed = AtomicWriteJson(p, cleaned);
                    }
                    catch { flushed = false; }
                    if (flushed)
                    {
                        try { _json.Remove("apiKey"); } catch { }
                        try { _lastMigrationError = null; } catch { }
                    }
                    else
                    {
                        try { _lastMigrationError = "config write failed; plaintext apiKey retained"; } catch { }
                    }
                }
            }
            catch { }
        }

        private static bool AtomicWriteJson(string path, JToken token)
        {
            string tmp = null;
            try
            {
                if (string.IsNullOrEmpty(path) || token == null) return false;
                string dir = null;
                try { dir = Path.GetDirectoryName(path); }
                catch { return false; }
                try { if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir); }
                catch { return false; }
                try { tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp"; }
                catch { return false; }
                try
                {
                    File.WriteAllText(tmp, token.ToString(Newtonsoft.Json.Formatting.None));
                }
                catch
                {
                    try { if (tmp != null && File.Exists(tmp)) File.Delete(tmp); } catch { }
                    return false;
                }
                bool replaced = false;
                try
                {
                    if (File.Exists(path)) File.Replace(tmp, path, null);
                    else File.Move(tmp, path);
                    replaced = true;
                }
                catch
                {
                    replaced = false;
                }
                if (!replaced)
                {
                    try { File.Copy(tmp, path, true); }
                    catch
                    {
                        try { if (tmp != null && File.Exists(tmp)) File.Delete(tmp); } catch { }
                        return false;
                    }
                }
                try { if (tmp != null && File.Exists(tmp)) File.Delete(tmp); } catch { }
                try { if (!File.Exists(path)) return false; }
                catch { return false; }
                return true;
            }
            catch { return false; }
        }
    }
}
