# Installing Forge

## Signed installer (recommended once released)

The installer project (`installer/`, WiX v4) produces a single-file **Forge-Setup.msi** that registers the add-in for you — no `regasm`, no `.bat`. A **signed** MSI installs on Smart App Control ON machines and the flow is: download from GitHub Releases → run → enable Forge in SolidWorks → Tools → Add-ins.

Status: the pipeline is ready but **no signed MSI exists in this repo**. Signing requires the project owner to configure SignPath (see `installer/signpath/README.md`); every MSI built locally here is unsigned.

Local unsigned build (Smart App Control must be off — see the note under Install; on some Windows builds that switch is one-way and cannot be re-enabled without reinstalling Windows):

```
powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1           # unsigned
powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1 -Sign -CertThumbprint <sha1>
```

Opt-in signing as a post-build step (needs the secrets documented in `installer/signpath/README.md`):

```
powershell -ExecutionPolicy Bypass -File installer\sign-with-signpath.ps1 -MsiPath dist\Forge-Setup-<version>.msi
```

The script writes `dist\Forge-Setup-<version>.signed.msi` and fails loudly when secrets are absent — it never labels an unsigned file as signed. Verify the result:

```
$sig = Get-AuthenticodeSignature -FilePath dist\Forge-Setup-<version>.signed.msi
$sig.Status
$sig.SignerCertificate.Subject
```

`Status` must report `Valid`. An unsigned local build reports `NotSigned` at the same command.

Upgrade identity: both `installer/Product.wxs` and `installer/Product.Inventor.wxs` use an auto-generated `ProductCode="*"` with a stable `UpgradeCode`, so `<MajorUpgrade>` actually upgrades. Because the ProductCode changes every build, never pin one.

Winget packaging: CI publishes only the signed artifact, so `winget/Forge.Forge.installer.yaml` points at `Forge-Setup-<version>.signed.msi` (never the unsigned `.msi`). Fill `InstallerSha256` from the signed artifact of that exact release:

```
(Get-FileHash dist\Forge-Setup-<version>.signed.msi -Algorithm SHA256).Hash
```

### Inventor MSI (same generator, separate package)

`installer/Product.Inventor.wxs` + `installer/Forge.Inventor.Setup.wixproj` package the Inventor add-in (now building green) as **Forge-Inventor-Setup.msi**, using the same fragment generator as the SolidWorks package:

```
powershell -ExecutionPolicy Bypass -File installer\build-msi.ps1 -Inventor
```

This harvests the Inventor output into `installer/InventorFileComponents.wxs` (`InventorAddinFiles` group, gitignored) and writes `dist\Forge-Inventor-Setup-<version>.msi` (version from `Product.Inventor.wxs`). The Inventor package needs no RegAsm step — the `.addin` manifest registers via Inventor's Addins folder. The default (no flag) build is unchanged: `dist\Forge-Setup-<version>.msi` from the SolidWorks output.

## From source (current path)

Build, register, and configure the SolidWorks add-in from source.

## Prereqs

- Windows, SolidWorks 2022+ (3DEXPERIENCE and desktop installs both work)
- .NET Framework 4.8
- Visual Studio 2022 (or Build Tools)

## Build

From the repo root:

```
dotnet build solidworks/Forge.SolidWorks.csproj -c Release -p:Platform=x64
dotnet build solidworks/Forge.SolidWorks.csproj -c Release -p:Platform=x64 -p:SwInteropRoot="C:\Program Files\Dassault Systemes\SOLIDWORKS 3DEXPERIENCE R2026x\SOLIDWORKS\api\redist"
dotnet build solidworks/Forge.SolidWorks.csproj -c Release -p:Platform=x64 -p:SwInteropRoot="..\lib\sw-interop"
```

Close SolidWorks before every rebuild — the DLL is locked while SW is open (error MSB3027). SW process gating still applies to all three forms above.

If your SolidWorks install is not under the default path, add `-p:SwInteropRoot="<install>\SOLIDWORKS\api\redist"` (absolute, used unchanged) to the build (see `docs/BUILD.md`). A relative explicit path such as `-p:SwInteropRoot="..\lib\sw-interop"` resolves against the project directory (`solidworks/`), not the shell CWD.

## Install

1. Register the add-in with RegAsm (admin PowerShell). Use the full Framework64 path
   (same binary `solidworks/Register-Forge.bat` uses) with an absolute DLL path:

   ```
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\RegAsm.exe /codebase "C:\<path-to-repo>\solidworks\bin\x64\Release\Forge.SolidWorks.dll"
   ```

2. In SolidWorks: **Tools → Add-ins** → check **Forge**.

The Forge panel appears as a task pane inside SolidWorks.

> **Registration ownership.** The MSI is the single owner of the SolidWorks discovery keys
> `HKLM\SOFTWARE\SolidWorks\Addins\{GUID}` and `HKLM\SOFTWARE\SolidWorks\AddInsStartup\{GUID}`
> (`installer/Product.wxs`): it writes both on install, re-registers them on repair/upgrade
> (`NOT REMOVE`), and removes the same keys on uninstall/upgrade. RegAsm (the `RegForgeCom` /
> `UnregForgeCom` actions, same registration as `solidworks/Register-Forge.bat`) exists only to
> register the COM class itself (`HKCR\CLSID` + ProgId). The deferred SYSTEM action never targets
> per-user `HKCU` startup state — the effective startup state is the MSI-owned `HKLM`
> `AddInsStartup` key, so there is exactly one writer and one remover per key.

> **Panel never appears?** Windows Smart App Control blocks unsigned code from loading regardless of file-unblocking or Defender exclusions. A locally built (unsigned) MSI requires Smart App Control off (Windows Security → App & browser control); on some builds that switch is one-way — it can't be re-enabled without reinstalling Windows. Signed release MSIs (see above) are trusted with Smart App Control on.

## Configure a provider

Unlike Kilo there is no sign-in, zero-config provider, or provisioning wizard: `/connect` and `/provider` only open Settings or switch slugs. Create `config.json` + a key as below, or run keyless — the deterministic local parser handles a large part of the catalog with no provider at all.

Forge reads chat settings from `%APPDATA%\Forge\config.json`. **Provider API keys** never live in the config file (they use per-slug DPAPI files or env vars) — but custom-provider header **templates** and MCP server `headers`/`env` are plain config values stored in `config.json` / `mcp.json`. Resolution order, everywhere: (1) per-slug DPAPI file `%APPDATA%\Forge\keys\<slug>.key` (e.g. `nvidia.key`), (2) per-slug env var, (3) the legacy shared client-id file (auto-adopted under the slug on first use), (4) the bare `FORGE_PROVIDER_KEY` fallback. For `opencode`, `OPENCODE_API_KEY` (Kilo parity) is accepted between (2) and (3); with no key found anywhere, Forge sends the literal bearer token `public` — **no key = free models only (public)**. For `opencode-go` the same chain applies (`FORGE_PROVIDER_KEY_OPENCODE_GO` then `OPENCODE_API_KEY`), but a paid subscription key is **required**: no `public` fallback — with no key Forge refuses with `OpenCode Go subscription required`.

| Slug | Per-slug env var |
|---|---|
| `deepseek` | `FORGE_PROVIDER_KEY_DEEPSEEK` |
| `openrouter` | `FORGE_PROVIDER_KEY_OPENROUTER` |
| `nvidia` | `FORGE_PROVIDER_KEY_NVIDIA` |
| `openai` | `FORGE_PROVIDER_KEY_OPENAI` |
| `anthropic` | `FORGE_PROVIDER_KEY_ANTHROPIC` |
| `opencode` | `FORGE_PROVIDER_KEY_OPENCODE` (also `OPENCODE_API_KEY`, Kilo parity; no key → `public`, free models only) |
| `opencode-go` | `FORGE_PROVIDER_KEY_OPENCODE_GO` (also `OPENCODE_API_KEY`, Kilo parity; key required → `OpenCode Go subscription required`, never `public`) |
| `kilo` | `FORGE_PROVIDER_KEY_KILO` (optional; no key → `anonymous`, rotating free models only) |
| `codex` | — (ChatGPT Plus/Pro subscription; Settings → Sign in with ChatGPT, no API key) |
| `ollama` | — (local, no key) |

`opencode` targets the OpenCode Zen gateway at `https://opencode.ai/zen/v1` using OpenAI-compatible chat completions. Scope: the chat-completions model families (`glm` / `kimi` / `minimax` / `deepseek` / `qwen` / `grok` / `nemotron` / `ling` / `mimo` / `big-pickle`, per `OpenCodeChatFamilies`) — zen's GPT-family models use `/v1/responses` and claude/qwen-plus use `/v1/messages`, which the `opencode` preset does not implement (those wire paths exist only on `opencode-go`). No key is required: the gateway serves zero-cost models with the `public` bearer token.

`opencode-go` targets the sibling OpenCode Go subscription gateway at `https://opencode.ai/zen/go/v1` and routes per model id (`ProviderFactory.WirePathFor` / `ResolveFor`): chat-completions families (`glm` / `kimi` / `deepseek` / `mimo` / `longcat` / `hy` / `space-bunny` / `minimax`, per `OpenCodeGoChatFamilies` — digit-suffixed ids such as `hy3-preview`, `hy4` and `minimax-m3` are grouped under their leading family) stay on OpenAI-compatible chat; Responses-only `grok-*`, `gpt-*-luna`, `muse-spark-*` go through the `OpenAiResponsesClient` (POST `<base>/responses`, `IsResponsesModel`); Messages-only `qwen3.7`/`3.8` and `qwen3.*-max/plus`, `jev`, `claude-*`, `gemini-*` go through `AnthropicClient` pointed at the zen/go base URL (`IsGoMessagesModel`). The model picker lists all three families (the family filter admits any id whose wire path is not `chat`). A paid subscription key is still required (no `public` fallback — with no key Forge refuses with `OpenCode Go subscription required`), and `x-opencode-session` is now stamped per run (`ProviderOptions.SessionId` preferred over the static provider, so concurrent runs never share a session id). Subscription usage/limits are surfaced through the `usageGo` panel→host action: with `opencode-go` active the context popover shows a Usage affordance that posts `{action:"usageGo"}`, and the host replies `{type:"usageGo", meters:{rolling,weekly,monthly}, rawAvailable}` (or an `error` when the provider is not opencode-go / no key / no subscription), rendered as a compact card with percent used, status (`ok` / `rate-limited`) and localized reset time per meter — three meters, no spend/cost breakdown — plus a "limits not reported by the gateway" note when `rawAvailable` is false. Unknown Go model ids use the approximate 128k context-window fallback — no per-model window numbers are invented.

`kilo` targets the Kilo AI gateway at `https://ai-gateway.kilo.ai/api/v1` using OpenAI-compatible chat completions. No key is required: the gateway serves a rotating zero-price set with the `anonymous` bearer token (default model `kilo-auto/free`, the gateway's free auto-router). The model picker lists only the free entries — filtered live from `GET /models` by `isFree` / zero pricing / `:free`-style ids plus the shared non-chat guards — and badges them from the same catalog data, so unmarked free models (e.g. `stealth/glyph-cluster`) still show correctly. A saved `FORGE_PROVIDER_KEY_KILO` is honored when present and unlocks the paid catalog + higher limits (never forced to `anonymous`; contrast `opencode`, which always forces `public`).

`codex` is the ChatGPT Plus/Pro subscription path (Kilo parity with Kilo's Codex provider): OAuth 2.0 PKCE against `https://auth.openai.com` (same client id and scopes as Kilo), tokens stored DPAPI-encrypted, and transport through the Codex Responses endpoint `https://chatgpt.com/backend-api/codex/responses` with the OAuth access token plus the `ChatGPT-Account-Id` header. No API key is involved — `saveKey` refuses `codex`, and there is no `FORGE_PROVIDER_KEY_CODEX`. Sign in from Settings → Sign in with ChatGPT (browser flow on localhost:1455, or the headless device code at `chatgpt.com/codex/device`); the picker serves a live roster: Kilo's allow-list plus models.dev admissions under Kilo's rule (gpt major > 5 or 5.minor > 4, minus `gpt-5.5-pro`/`gpt-5.6`, chat type only, never deprecated), cached 24h with baked fallback. Runs refresh an expired access token automatically; a revoked refresh token reports "sign in again". Context windows come from the catalog when known (`gpt-5.5` pinned to Kilo's 400k/128k Codex override).

Slugs normalize to uppercase with non-alphanumerics as underscores, so a custom slug like `corp-gw` maps to `FORGE_PROVIDER_KEY_CORP_GW` (`openai-compatible` is a reserved built-in slug — never use it as a custom slug).

| Picker slug | `config.json` `provider` (client id) |
|---|---|
| `deepseek` | `openai-compatible` |
| `openrouter` | `openai-compatible` |
| `nvidia` | `openai-compatible` |
| `openai` | `openai-compatible` |
| `opencode` | `openai-compatible` |
| `opencode-go` | `openai-compatible` |
| `kilo` | `openai-compatible` |
| `codex` | `codex` |
| `ollama` | `openai-compatible` |
| `anthropic` | `anthropic` |
| `corp-gw` (custom example) | `openai-compatible` (or `anthropic`, per the custom `kind`) |

1. Create `%APPDATA%\Forge\config.json`:

   ```json
   {
     "provider": "openai-compatible",
     "baseUrl": "https://api.deepseek.com/v1",
     "model": "deepseek-flash",
     "smallModel": "deepseek-flash"
   }
   ```

`smallModel` is optional: rewrite chores (enhance, compaction summaries) use it when set, else a built-in cheap default per provider (DeepSeek→`deepseek-flash`, OpenAI→`gpt-6-luna`, Anthropic→`claude-haiku-4-5`; OpenCode Zen / OpenCode Go→`glm-5.3-flash`, the live-catalog default; Kilo→`kilo-auto/free`, the gateway's free auto-router), else the current model.

2. Set the provider API key as an environment variable — never in the config file:

   ```
   setx FORGE_PROVIDER_KEY "sk-..."   (then restart SolidWorks)
   ```

| Provider | `provider` | `baseUrl` |
|---|---|---|
| Anthropic | `anthropic` | `https://api.anthropic.com/v1` |
| OpenAI | `openai-compatible` | `https://api.openai.com/v1` |
| DeepSeek | `openai-compatible` | `https://api.deepseek.com/v1` |
| OpenRouter | `openai-compatible` | `https://openrouter.ai/api/v1` |
| OpenCode Zen | `openai-compatible` | `https://opencode.ai/zen/v1` |
| OpenCode Go | `openai-compatible` | `https://opencode.ai/zen/go/v1` |
| Kilo | `openai-compatible` | `https://ai-gateway.kilo.ai/api/v1` |
| Codex (ChatGPT) | `codex` | `https://chatgpt.com/backend-api/codex` |
| NVIDIA NIM | `openai-compatible` | `https://integrate.api.nvidia.com/v1` |
| Ollama (local) | `openai-compatible` | `http://localhost:11434/v1` |

### config.json fields written by the panel

`config.example.json` ships only `provider`, `baseUrl`, `model` and `autoApprove`. The Settings cog and command handlers add these keys to the same file at runtime:

| Key | Values | Written by |
|---|---|---|
| `autoApprove` | `{ "master": bool, "read": bool, "build": bool, "destructive": bool }` | `🛡` shield, `/auto-approve`, Settings → Auto-approve |
| `workStyle` | `"review-first"` or `"high-autonomy"` (default high-autonomy). `review-first` sets auto-approve master OFF; `high-autonomy` sets it ON. Both leave destructive gated. | Settings → Work style |
| `reasoningEffort` | `none`, `low`, `medium`, `high`, `xhigh`, `max` (global); per-model override as `reasoningEffort_<modelKey>` | Model-picker effort row, Shift+Tab cycling |
| `compactOn` | bool | Settings → Auto-compact |
| `compactThresholdPct` | 1–100 % (default 60); clamped on host `setCompact` and Settings input; 0/negative keeps the default (host falls back to stored config, then 60) | Settings → Compact at |
| `compactReservedTokens` | ≤ 0 = unset sentinel, resolved per run to `min(20 000, per-model max output)` (`ResolveCompactionReserve`, via `DefaultMaxOutput()`); a positive value overrides | Settings → Reserved tokens |
| `compactTailTurns` | Normalizes to 2..10: ≤ 0 → 2, > 10 → 10 (`ConfigureCompaction`, re-applied in `CompactHistoryIfNeeded`; panel clamps 1–10) | Settings → Tail turns |
| `customModels.<slug>` | `[{ "id": "...", "label": "..." }]` | Settings → Custom models |
| `customProviders[]` | `{ "slug", "label", "kind": "openai-compatible"|"anthropic", "baseUrl", "headers": {...} }` | Settings → Custom providers |
| `agents[]` | `[{ "name", "description", "systemPrompt", "tools[]", "model" }]` — max 12 roles, unique non-empty names, built-in names (`general`/`explore`/`verifier`) overridable once; `tools` is an array of tool-name strings (blank = all tools); `model` blank/`null` = current chat model | `/agents` roster, Settings → Subagents, hand-edited `config.json` |

Custom-provider `headers` values are stored **as raw templates** in `config.json` (plain config values, not DPAPI secrets) and support `{env:VAR}`, `${VAR}` and `%VAR%` templating. `ParseProviderHeaders` keeps the template verbatim; `ExpandedProviderHeaders` → `ExpandEnvTokens` resolves `{env:VAR}` against the process environment **at request time** into `ProviderOptions.Headers` / `McpBuild.ProviderHeaders`. Unresolved tokens are left in place and reported. MCP server request `headers` in `mcp.json` are likewise plain config values but **do** expand the same three token forms at use time (`McpBridge.ExpandHeaderValue`, per request on both HTTP transports); stdio `env` values expand `{env:VAR}`/`${VAR}`/`%VAR%` at launch (matching `McpBridge.ExpandHeaderValue`) and auth-family keys throw on unexpanded placeholders; `cwd` expands the same three token forms via `ExpandAndCheckCwd` and throws on unexpanded placeholders. The base URL is checked against other custom providers and built-in presets, reserved built-in slugs are rejected, and at most 20 custom providers are allowed. Removing the active custom provider falls back to DeepSeek; its key and model ids are kept on disk.

## Multi-part builds via the SolidWorks-MCP server (optional)

Chat routes assembly and 3+-step from-scratch builds to the
[SolidWorks-MCP](https://github.com/hjbaard/SolidWorks-MCP) server, which Forge launches itself —
no extra setup beyond what the server needs:

1. Install uv from `astral.sh/uv` (you already need Python 3.11+).
2. With SolidWorks open, run `uvx solidworks-mcp --selftest` once to verify your install.
3. Ask Forge to build something multi-part — it starts the server on first use.

Override the launch in `%APPDATA%\Forge\mcp.json`. Each `servers[]` entry takes `{name, type, command, args, env, cwd, url, headers, enabled, timeoutMs, startTimeoutMs, watchPaths, alwaysAllow, disabledTools, oauth:{clientId,authorizationUrl,tokenUrl,scope[],redirectPort}}`; `type` (`stdio` / `http` / `sse`) defaults to `stdio`:

```json
{
  "servers": [
    { "name": "default", "type": "stdio", "command": "uvx", "args": ["solidworks-mcp"], "env": {}, "cwd": "", "enabled": true, "timeoutMs": 300000,
      "watchPaths": [], "alwaysAllow": [], "disabledTools": [] },
    { "name": "remote", "type": "http", "url": "https://example.com/mcp", "headers": { "Authorization": "Bearer {env:MY_MCP_TOKEN}" }, "enabled": true, "timeoutMs": 15000 },
    { "name": "legacy", "type": "sse", "url": "https://example.com/sse", "enabled": true,
      "oauth": { "clientId": "<id>", "authorizationUrl": "https://example.com/authorize", "tokenUrl": "https://example.com/token", "scope": ["mcp"], "redirectPort": 53821 } }
  ]
}
```

Never paste a raw token into `mcp.json`; raw headers persist plaintext — use `{env:VAR}`.

- For `stdio`, `command` (+ `args`) launches the server; `env` values expand `{env:VAR}` / `${VAR}` / `%VAR%` at launch and `cwd` sets the working directory. Auth-family keys throw on unexpanded placeholders just like HTTP headers.
- For `type: "http"`, `url` is required and `headers` are sent on each request, with `{env:VAR}` / `${VAR}` / `%VAR%` tokens expanded at use time (`ExpandHeaderValue`). Both JSON and SSE responses are accepted, and a `Mcp-Session-Id` returned by the server is echoed on later calls. Failed HTTP connections are re-handshaken on the next route.
- For `type: "sse"` (legacy SSE-only transport), `url` is the event-stream endpoint: the bridge opens a GET event stream, discovers the POST endpoint, then POSTs JSON-RPC to it. Header expansion and OAuth apply the same as `http`.
- `oauth` enables per-server OAuth: `StartOAuthAsync` runs a PKCE flow through the system browser with a `127.0.0.1` loopback listener (default port 53821, overridable via `redirectPort`), stores the DPAPI-encrypted token in `%APPDATA%\Forge\mcp-oauth\` as one hashed file per server per project/credential (SHA-256 of project scope + server + `tokenUrl` + `clientId`; old-scope files are not reused; never in `mcp.json`), injects it as a Bearer token per request with proactive refresh, and surfaces `none` / `configured` / `authenticated` / `expired` / `needs_auth` status with a Sign in / Sign out UI.
- Timeouts: `timeoutMs` is the per-call timeout in **milliseconds** — default **300000 ms (300 s) for stdio / 15000 ms (15 s) for HTTP**, with a **1 s minimum** in config. Stdio keeps a long default because the first run can download the MCP package and the server may start slowly; remote HTTP stays short for Kilo parity (15 s). `startTimeoutMs` covers launch+handshake and follows `timeoutMs` when unset, but the initialize handshake is bumped to **60 s** whenever the configured value is ≤ 30 s (so a legacy 30 s config still gets a 60 s handshake). The Settings UI shows seconds. A separate catalog fetch is bounded to 60 s (`CatalogPerServerTimeoutMs`) so one dead server can't block the whole run.
- `enabled: false` disables that server; multi-part builds will ask you to re-enable it. Routing is ordered failover across enabled servers.
- `watchPaths` lists local paths that, when changed, auto-restart that server (2 s poll by design — no native file watcher). `alwaysAllow` and `disabledTools` are per-server glob lists applied to tool names (qualified `{server}_{tool}` or bare); disabled tools are filtered from the catalog.
- The legacy flat form (`{ "command": "uvx", "args": [...], ... }` with no `servers` key) auto-migrates in-memory to `servers[0]` named `"default"` (`McpBridge.LoadServers`); the `servers[]` form is written back on the next save.

Settings → MCP servers exposes the ordered list with add/edit (`mcpAdd`/`mcpUpdate`), start/stop (`mcpStart`/`mcpStop`), enable/timeout (`mcpSet`), delete (`mcpRemove`), per-server Ping (`mcpPing` with an `rtt` badge), OAuth Sign in / Sign out (`mcpOAuthStart`/`mcpOAuthClear` with an auth-status badge), and a per-server log viewer (built from a bounded stdio stderr tail). Start/stop act immediately; enable/transport/timeout take effect on the next build. `/mcps` lists servers in chat and accepts `enable|disable|start|stop <name>` and `timeout <name> <secs>` (name omittable when only one server is configured).

Tool names are namespaced `{server}_{tool}` for permission keys; calls resolve qualified name → bare name → glob for back-compat. A winning server's `initialize` instructions are injected into the agent system prompt (4 KB cap) and omitted when every tool of that server is denied. Five read-only tools — `list_mcp_resources`, `list_mcp_resource_templates`, `read_mcp_resource`, `list_mcp_prompts`, `get_mcp_prompt` — expose MCP resources and prompts to the agent (all approval-gated, 8 KB result caps). When a server's tool list changes, the host forwards `mcpToolsChanged` and the panel shows a non-blocking toast ("the next run will use the new list").

### Workspace roots

The client declares `roots:{listChanged:true}` in the MCP `initialize` handshake. Computed roots are the active assembly directory (named from file/folder) plus `%APPDATA%\Forge` ("Forge configuration"), exposed as `file:///` URIs via `McpBridge.ConfigureRoots` / `ToRootsFileUri` (`RootsSnapshot` / `SnapshotRoots`).

Incoming server→client `roots/list` requests are answered with `{roots:[{uri,name}]}` over all three transports (stdio `WriteLine`, http `PostRootsReplyAsync`, sse `TryReplyRootsRequest` paths in `McpBridge`): requests without an `id` are notifications and are ignored, and empty roots are still answered. On scope change (`SyncMcpProjectScope`), the host sends `notifications/roots/list_changed` (`NotifyRootsChanged`).

Host action `mcpRoots` returns `{type:"mcpRoots",roots,configured}` (`RootsPayload` via `TryGetMcpRoots` / `SendMcpRootsBestEffort`) at startup and on request; failures are non-terminal `{type:"status"}` messages and `mcpRoots` is informational (never finishes a live turn). The panel shows `/roots` (reserved in `ForgeCommands`, listed in `SLASH_KNOWN`) as a Workspace-roots card (`MCP_ROOTS` / `mcpRootsCard`, 20-row display cap in Settings) with name + uri and a `roots/list` note, plus a Settings → MCP read-only Workspace roots list (`#mcprootslist`) with Refresh (`#mcprootsrefresh` posts `mcpRoots`).

Known delta: roots are derived only (no arbitrary user-edited root list), held as an in-process snapshot only, with no MCP sampling/elicitation support.

### Project-scoped MCP config

When a SolidWorks document is open, server edits are written per project to `%APPDATA%\Forge\mcp-projects\<hash>.json`, keyed by the active document's path (`ProjectKeyForAssembly(ActiveAssemblyPath())`); project entries are merged over the global `mcp.json` by server name. OAuth tokens follow the same project scope — one hashed file per server per project/credential in `%APPDATA%\Forge\mcp-oauth\`. With no document open, edits go to the global file.

Still non-goals: the MCP marketplace, and repo-local `.mcp.json` files (project scope is assembly-keyed instead — see `docs/KILO-PARITY.md`, "Known deltas / non-goals").

## Keyless mode

With no provider configured and no key set, the deterministic local parser handles a large part of the catalog — free, offline, instant.

## Using the chat

### Composer layout and keyboard

The composer is a single box pinned to the bottom. Its textarea grows to `50vh` and can be dragged taller (to `70vh`) with the grip above it; double-click the grip to reset. The inline bottom bar holds `🛡` (auto-approve master), `📎` Attach, `✨ Enhance` (with `↩` undo after enhancing), the `▲` model pill (which also shows the current reasoning-effort chip), `↻` Regenerate, and the round `➤` Send button. While a run is active, Send morphs into a red `■` Stop button; clicking it or pressing `Esc` interrupts and keeps any partial thinking.

`Enter` sends · `Shift+Enter` inserts a line · `Esc` closes popovers, then stops a run · `↑`/`↓` recalls sent prompts (draft preserved) · `Ctrl/Cmd+F` opens the transcript find bar · `/` opens the slash-command dropdown · `Shift+Tab` in the composer cycles reasoning effort when the current model supports it.

### Keyboard shortcuts

Press `?` (Shift+/) outside any input, type `/shortcuts` or `/keys`, or click the `?` button in the top bar to open the shortcut overlay. Type to filter the rows; `Esc` or clicking outside the card closes it.

| Keys | Action |
|---|---|
| `Enter` | Send the prompt |
| `Shift+Enter` | New line in the composer |
| `↑` / `↓` | Previous / next sent prompt (draft preserved; only at the first / last line) |
| `Ctrl/Cmd+F` | Transcript find (`#findbar`, match count, match-case toggle) |
| `Ctrl/Cmd+K` | Command palette (`#cmdpalette`) |
| `Esc` | Close popovers, then stop the run, then dismiss approval |
| `Ctrl/Cmd+Z` | Restore the draft from before Enhance |
| `Shift+Tab` | Cycle reasoning effort (on models that support it) |
| `/` | Slash-command autocomplete (`Enter`/`Tab` accepts, arrows move, `Esc` closes) |
| `@` | Mention a file (`Enter`/`Tab` accepts, arrows move, `Esc` closes) |
| `Ctrl+V` | Paste files to attach them (10 MB per file, first 3 files) |
| per-turn row | `↩ revert` · `↻ resend` · `⧉ copy` · `⑂ fork` · `⤷ continue` (interrupted turns) — click any of them |

### Streaming and turn actions

Thinking blocks stream live with a `live · Ns` timer; a 120-second inactivity watchdog marks a silent block `Interrupted — partial thinking kept` rather than dropping it. Each finished turn gets a small action row: `↩ revert` (conversation-only — the CAD model is untouched), `↻ resend` (revert then re-run that prompt, no duplicate user turn), `⧉ copy` (answer), `⑂ fork` (start a new local chat from that turn), and, on an interrupted turn, `⤷ continue` (re-run the prompt without adding a new user turn).

### Follow-up queue

Sending while a run is active adds the message to a per-chat follow-up queue instead of starting a second run. The queue strip lets you edit (`✎`), move up/down (`↑`/`↓`), send now (`➤`), delete (`✕`) or pause/resume the whole queue. Each chat's queue is saved under `%APPDATA%\Forge\agent\<sid>.queue.json` and the next item auto-dispatches when the current run finishes.

### Task list / todos

The agent-maintained task list (the Kilo analogue is the agent task/todo list shown in the UI). Each session keeps its own list in `%APPDATA%\Forge\agent\<safe-sid>.todos.json` (legacy `nosid.todos.json` is read as a fallback when the session sid is invalid). Items are `{id, content, status, priority}` with `status` one of `pending` / `in_progress` / `completed` / `cancelled` and `priority` one of `high` / `medium` / `low`. Limits: max 50 items, `id` must match `^[A-Za-z0-9_-]{1,64}$`, `content` 1–240 chars; writes replace the whole list atomically and validation failures arrive as non-terminal `{type:"status"}` messages that never interrupt a run.

Agent tools (in both plan and agent-loop catalogs): `list_todos` (no args) reads the current list, `write_todos {todos:[...]}` replaces it; both emit `{type:"todos", sid, todos:[...]}` to the panel. Host actions: `todosGet {sid?}` (request the list), `todosSet {sid, id}` (toggle one item) and optional `todosReplace {sid, todos}` (whole-list replace); the host sends the `todos` payload on request, after every toggle/replace, and on session restore.

The panel renders a distinct `.todocard` with progress plus one row per todo (checkbox + priority badge, 50-row display cap): clicking a checkbox posts `todosSet` to toggle that item. `/todos` lists the current session's todos in chat. `todos` is informational (`INFORMATIONAL_TYPES`) and never finishes a live turn. The card clears on an empty list or new chat and rehydrates from the `todos` payload on history restore. `/todos` is a reserved built-in in `ForgeCommands`, so it appears in the command-palette roster and cannot be overridden by a custom command.

### Plan approval

The Kilo analogue is the plan/act flow with `plan` + `plan_exit` (a plan is presented for user approval before execution).

Agent tools (in both plan and agent-loop catalogs): `present_plan {title, steps, risks}` emits a review card and awaits the user's decision; `plan_status` reports the pending/last plan. Schemas/caps: `title` 1–200 chars, `steps` 1–30 items of 1–240 chars each, `risks` 0–30 items of 1–240 chars each; validation failures arrive as non-terminal `{type:"status"}` messages. The tool waits up to 10 minutes for a decision and honors run cancellation (stop/`Esc` releases the wait); on approve it returns `Ok:true, Text:"Plan approved. Proceed."`, on reject/revise `Ok:false, Text:"Plan rejected/revised — <note>"`, on timeout `Ok:false` with a timeout note.

Host action: `planDecision {sid, id, decision, note}` with `decision` one of `approve`/`reject`/`revise`; failures are non-terminal `{type:"status"}` and never `answer`. Host→panel payload: `{type:"plan", sid, id, title, steps, risks, status:"pending|approved|rejected|revised|timeout|cancelled", note}` — sent on present, on every decision/timeout, and on session restore; the card passes through Send funnels unchanged. `plan` is informational (`INFORMATIONAL_TYPES`) and never ends a live turn. The last plan per session persists to `%APPDATA%\Forge\agent\<safe-sid>.plan.json` (`ForgePlans.PendingPlan`/`LastPlan`/`Payload`, resolved via `McpBuild.ResolvePlan(sid,id,decision,note)` → bool).

The panel renders a distinct `.plancard` with Approve / Revise / Reject buttons (Revise/Reject attach the note typed with the card), a status badge (`pending`/`approved`/`rejected`/`revised`/`timeout`/`cancelled`), and collapse-on-terminal; `clearPanel` clears the card. `/plan` re-requests the current session's plan status in chat. `/plan` is a reserved built-in in `ForgeCommands`, so it appears in the command-palette roster and cannot be overridden by a custom command.

### Model picker

The `▲` pill shows the short model id (or `model` when none is set). Its popover has a search box, an effort row (`none`/`low`/`medium`/`high`/`xhigh`/`max`), the list, and a footer with a `Free only` filter, a count, and ↻ Refresh. Rows are grouped as pinned `Custom`, `🕘 Recent`, Favorites, then by vendor when several vendors are present; the list is capped (refine the search for more). Each row can show `Free` / `BYOK` badges; `ⓘ` opens a detail panel with context window (marked `~` when approximate), max output, capabilities, key type, and pricing — live `$input / $output per 1M tokens` when the upstream `/models` list reports prices (OpenCode Zen/Go, OpenRouter), otherwise **"pricing unknown"** (no prices are invented). Star toggles a favorite (`forge_fav_models`); the last five picks go to `forge_recent_models`. Keyboard: Up/Down/Home/End move, Enter picks, Esc closes. Switching applies to the next run.

OpenAI-compatible providers fetch a live list on Refresh; for `opencode-go` the list includes the responses-only and messages-only families alongside chat families (admitted by `WirePathFor`). Anthropic-wire endpoints (the `anthropic` preset and custom providers with kind `anthropic`) have no model-list endpoint and report **one fixed model** — "One fixed model on this provider — nothing to load." Set the id in `config.json` or via a custom model entry.

### Enhance

`✨ Enhance` rewrites the current draft into a build-ready spec via the host `enhance` action (needs SolidWorks connected and a provider key for the current slug, except Ollama). The rewritten text replaces the draft and a `↩` button appears; clicking it — or `Ctrl/Cmd+Z` immediately after enhancing — restores the pre-enhance draft. Typing a new character clears the undo state. Empty draft inserts hint text instead of sending.

### Prompt history and chat history

`↑` recalls the previous sent prompt, `↓` moves newer (persisted in `forge_history`, last 100). Navigation only triggers on the first/last line so multiline editing keeps caret movement; the unsent draft is stashed on the first `↑` and restored when paging past the newest.

The chat-history popover (`🕘` / `/history`) lists chats most-recent-first with relative time, turn count and the model they were saved under. Search filters by title or prompt text; clicking a row restores that transcript and loads its agent conversation host-side, `✎` renames inline, `✕` deletes one chat, and `+ New chat` clears the panel. Rename/delete are mirrored host-side (`renameHistory`/`deleteHistory`: title and all `agent/<sid>.*` sidecars are updated or removed) so a deleted chat cannot be resurrected by `continue` or the queue. A restored transcript uses host `turns_data` as truth once per chat, and restored turns keep their resend/fork/copy/continue actions. History is quota-safe: on a full localStorage it progressively drops older turns, then whole chats, then strips thinking blocks; if it still cannot save, the chats stay in memory for the session and a warning is shown. If the browser cache is empty, the host can rebuild the visible transcript from its own persisted turns (`turns_data`).

### Session tree

The history popover has a List / Tree toggle `#htreeview` persisted as `forge_history_view` (`setHistView`/`syncHistView`; `renderHistoryList` dispatches to `renderHistoryFlat` / `renderHistoryTree`). Tree view nests by `parentOf` (`parentSid || subParentSid`, orphans as roots), includes ancestors of search matches, sorts siblings/roots newest-first, caps depth at 8 and rows at 30, shows `⑂ turn N` and `subagent` badges, and shares the `historyRow()` restore/rename/delete/keyboard handlers.

Host `forked` carries `{sid, sourceSid, turnIndex}` (`ForgePanel` send); the panel `PENDING_FORK` producer in the `{type:"forked"}` handler (plus immediate row patch) is consumed in `recordTurn()` as `parentSid`/`forkTurn` in `forge_sessions` (`loadSessions()` carries `parentSid`/`forkTurn`/`subParentSid`) and `subParentSid` is populated from `sub.parentSid` on `historyLoaded` (`SubagentSessionsFor` sidecars). `/tree` explicit `case` opens history in Tree view; it is reserved in `ForgeCommands` (`SLASH_KNOWN`) and present in the palette `builtIn` roster.

Known delta: the tree is derived from panel-local metadata (server-side `ForkSession` copies the transcript to a new `fork-*` sid with no parent links), subagent nodes come from sidecars, and there is no filesystem/git snapshot per branch.

### Revert, unrevert, regen

`↩ revert` (and `/undo`) stops any in-flight run, drops that turn and everything after it, truncates the host agent history to the kept turn count, puts the prompt back in the composer, and stashes the removed turns for one step. `/unrevert` (alias `/redo`) restores that stash — same chat only; a chat switch, provider change, or new message clears it. `↻` and `/regen` re-run the last non-command prompt. Revert is **conversation-only**: no SolidWorks document snapshot is taken or restored, so rebuild the model by re-running the prompt.

### Transcript compaction

`/compact` (aliases `/summarize`, `/smol`, `/condense`) folds older turns into a collapsed block; with a provider connected the host summarizes the folded text, otherwise a numbered titles digest is kept. Settings holds `Auto-compact`, `Compact at` (context-% threshold, default 60, clamped to 1–100 on both host `setCompact` and UI), `Reserved tokens` and `Tail turns`. A value of 0 (or negative) for the threshold keeps the current default (host falls back to stored config, then 60); a reserved value ≤ 0 is an unset sentinel resolved per run to `min(20 000, the model's max output)` (`ResolveCompactionReserve`, via `DefaultMaxOutput()`); tail normalizes to 2..10 (≤ 0 → 2, > 10 → 10; the panel clamps 1–10 before sending). The host fires once session context usage reaches that % of the model window and keeps the newest tail turns; unknown windows are approximate. The `Auto-compact` toggle disables it entirely. A 200-step runaway breaker caps agent loops regardless of approvals.

### Top bar

The `%` pill shows live context usage (used ÷ model window) with an "approx" label when the window is unknown; the adjacent `▾` opens a usage dropdown with tokens, turns, provider/model, completion tokens and agent-history counts. `🔍` toggles the find bar described above. `🗜` triggers manual compaction (refuses mid-run unless stopped).

### Slash commands

The dispatcher (`slashRun`) handles these built-in commands (aliases in parentheses), plus any custom commands from Settings → Commands:

`/new` (`/clear`) · `/compact` (`/summarize`, `/smol`, `/condense`) · `/undo` · `/redo` (`/unrevert`) · `/regen` (`/regenerate`) · `/copy` (`/copy-session`) · `/export` · `/model` (`/models`) · `/provider` (`/connect`) · `/mcps` · `/agents` · `/settings` · `/history` (`/sessions`, `/resume`, `/continue`) · `/rename` · `/thinking` (`/toggle-thinking`) · `/status` · `/review` · `/about` · `/help` · `/allow` · `/deny` (`/undeny`) · `/auto-approve` (`/autoapprove`, `/approve-all`, `/approveall`) · `/diff` · `/timeline` · `/share` · `/init` · `/themes` · `/tree` · `/roots` · `/todos` · `/plan` · `/skills` · `/tools` · `/shortcuts` (`/keys`)

Notes: `/export` downloads rendered turns as `forge-chat.md`; `/share` saves the transcript to a local file (local-only export — no remote link service; `revokeShare` is an unwired stub); `/diff` and `/timeline` are host-generated views; `/init` captures CAD context (below); `/themes` offers Dark/Light; `/agents` lists the subagent roster (below). `/continue` resumes the interrupted turn (falls back to opening chat history when nothing is interrupted) — the per-turn `⤷ continue` button does the same without opening history. Leading-`/` input never reaches the agent; unknown commands render the help text. There is no `/fork` or `/goal` slash command (forking is the per-turn button).

Answers support rendered markdown, including fenced code blocks with a copy button.

### Auto-approve

Settings holds `Auto-approve` (master) plus `Read tools`, `Build tools`, `Destructive` (pushed via `setAutoApprove`). The composer's `🛡` shield flips the same master switch as Settings/Auto-approve and `/auto-approve`; all four values persist in `config.json` under `autoApprove` and survive restarts, while destructive stays gated by its own toggle. Work style can change the master default (see config fields above). When a call needs consent the panel shows an approval card (`△ Permission required`, truncated JSON args, or the doom-loop text) with `Allow once` / `Allow always` / `Reject`. `/allow <tool>` and `/deny <tool>` append ordered rules to `%APPDATA%\Forge\approval-rules.json` (last match wins); `/undeny` removes them. Glob patterns are supported. Per-server `alwaysAllow` / `disabledTools` and per-tool allow/ask/deny (`tool-policy.json`) also apply.

### Subagents

`/agents` lists the active role roster (built-ins + customs) as a card with each role's tool count and model. The model-picker popover shows the same roster with a **Manage** link that opens Settings → Subagents.

**Settings → Subagents** manages custom roles: built-ins (`general`, `explore`, `verifier`) render as read-only rows (`built-in`, or `overridden` when a same-named custom exists); `+ Add` creates a custom role (name, description, systemPrompt, tools one-per-line, optional model override) with inline edit (`✎`) and delete (`✕`). Every add/edit/delete posts the full custom array (`agentsSave`); the host validates, reconfigures the agent core, persists to `config.json`, and replies with the merged roster. The roster reply carries each role's `systemPrompt`, so edited roles round-trip without destroying prompts. Roles added outside the panel (hand-edited `config.json`) are adopted into the panel list once on the first roster reply, prompts included.

**Settings → Subagents → Subagent limits** holds Max depth, Max fan-out, Child turns and Result cap (characters; 8192 ≈ 8 KB): numeric fields with an Unlimited toggle each. Unlimited sends `0`, and `0 = use ceiling`. Hard ceilings enforced host-side: depth 8, fan-out 32, child turns 500, result cap 65536 chars; the host clamps larger values to these ceilings. Every change posts `{action:"agentLimitsSave", maxDepth, maxFanout, maxChildTurns, maxResultCap}`; the host replies `{type:"agentLimits", ... comSerialized:true}` (sent at startup and after every save) and the panel repopulates the fields from that echo. COM serialization shows as a locked ON field: SolidWorks COM access is always serialized — not configurable.

`config.json` shape (optional; at most 12 roles, names unique case-insensitively):

```json
{
  "agents": [
    { "name": "researcher", "description": "read-only CAD analysis", "systemPrompt": "Measure twice, change nothing.", "tools": ["list_dimensions", "get_mass_properties"], "model": null }
  ]
}
```

- `tools`: array of tool-name strings; blank or missing means the role may use all tools.
- `model`: optional override; blank/`null` means the current chat model.
- Built-ins: `general` (all tools), `explore` (read-only CAD analysis), `verifier` (read-only + measurement). A custom entry with the same name overrides the built-in once (duplicates are rejected).

The main agent delegates through the **`spawn_agent`** tool (role + task), with serialized CAD tool access (one SolidWorks mutation path — no parallel CAD writes) and host-enforced depth / fan-out / child-turn / result-cap limits. Per-child status events (`started`/`queued`/`done`/`stopped`/`failed` with `parentSid`, `childSid`, `role`, `name`, `summary`) render as a distinct `.agentcard` in the transcript — header with role badge + name + status badge + expand/collapse caret + an independent Stop button (`{action:"agentStop", childSid}`, disabled/hidden once done/failed/stopped). The expanded body has tabs: Transcript (step/think/result trace), Actions (tool calls + child-tagged approval cards) and Summary (final `agentStatus` report). `agentTrace` (`parentSid`, `childSid`, `kind:"step"|"think"|"tool"|"error"|"result"`, `label`, `detail`, `at`) appends only inside that child's tabs — never as normal transcript steps — with a 200-entry cap per card so finished work stays collapsed to a compact summary line and never pollutes the parent chat. `agentLimits` and `agentTrace` are informational (`INFORMATIONAL_TYPES`) and never finish a live turn. Child sessions carry a persisted subagent marker and stay in chat history with a `subagent` tag: each `historyLoaded` reply includes a `subagents` array (`SubagentSessionsFor`, rows may include a persisted `trace`) that the panel merges into the history list, and restoring one uses the normal `loadHistory` path since child sids are persisted host-side — the card tabs hydrate from that persisted trace when available, otherwise the Transcript tab shows "Trace not saved for this subagent". Pressing Stop / `Esc` still cancels the run along with its child sessions; the per-card Stop halts one child independently.

### Custom commands

User slash commands live in `%APPDATA%\Forge\commands\<name>.md` (the Kilo analogue is `.kilo/command/*.md` — no repository-local directory is read). Each file is `---` frontmatter plus a prompt body:

```md
---
description: Summarize this part for a review
argument-hint: <part-name>
model: deepseek-flash
---
Summarize $ARGUMENTS for a design review, listing materials and key features.
```

- Frontmatter supports `description`, `argument-hint` and optional `model` only (not Kilo's `agent`/`tools` fields).
- Invocation: `/name` expands `$ARGUMENTS`, `{{args}}`, `$args`, and `$1`..`$9`. When args are missing but the command declares an argument-hint, the panel shows a usage card instead of running. An optional `model` pre-selects the picker before the run. Customs merge into slash autocomplete and `/help`. `commands` results are informational and never finish a live turn.
- Reserved names: built-in slash-command names are reserved and cannot be used for customs.
- Validation limits: name `^[a-z0-9][a-z0-9-_]{0,39}$`, unique case-insensitive, max 50 commands, body ≤ 8192 chars, description ≤ 160, argument-hint ≤ 120, model ≤ 200. Whole-save writes are atomic — any bad item aborts the save with no partial state.
- Host actions `commandsGet` / `commandsSave`; host→panel `{type:"commands", custom:[...], builtIn:[...]}` is sent at startup, navigation, and after saves. Validation errors arrive as non-terminal `{type:"status"}` messages and never interrupt a run.
- Settings → Commands adds/edits/deletes customs with a full-array save. Ctrl/Cmd+K opens the command palette searching built-ins + customs: it inserts `/name ` when the command has an argument hint or its body contains any args token (`$ARGUMENTS`, `{{args}}`, `$args`, `$1`..`$9`), or executes directly otherwise (args then expand to empty strings).

### Rules / instructions

Always-loaded instructions (the Kilo analogue is `AGENTS.md` / `.kilo/rules/*.md`). Forge stores global rules in `%APPDATA%\Forge\rules\*.md` and project rules in `%APPDATA%\Forge\rules-projects\<assembly-key>\*.md`, plain markdown files.

- File naming/validation limits: name `^[a-z0-9][a-z0-9-_]{0,39}$`, case-insensitive unique, max 20 per scope, body <=4096 chars, total <=24000 chars per scope, atomic whole-save.
- Host actions `rulesGet` / `rulesSave {scope, rules}`; host→panel `{type:"rules", global, project, projectKey, projectName}` sent at startup/navigation/after saves/on request.
- `McpBuild.ContextSection()` injects at most 8192 chars into the system prompt on each run (global first, then project), with honest truncation.
- Settings → Rules workflow: Global / Active project scopes editor (Active scope subtitle shows the assembly name from `projectName`, falling back to the hashed `projectKey`); `/rules` lists loaded rule names; `rules` is informational and never ends a live turn; Settings changes apply to the next run without restart.
- Validation failures and other rule errors arrive as non-terminal `{type:"status"}` messages and never interrupt a run.

### Skills

On-demand instructions (the Kilo analogue is `.kilo/skills/<name>/SKILL.md` with frontmatter, loaded on demand via a skill tool — no repo-local `.kilo/skills` directory is read). Forge stores one file per skill at `%APPDATA%\Forge\skills\<safe-name>\SKILL.md`:

```md
---
description: Refine sheet-metal bend notes for a review
---

Check bend radii against the shop table, then list ...
```

- Directory/frontmatter: each skill is `<safe-name>\SKILL.md` with `---\ndescription: ...\n---\n\n<body>`.
- Validation caps: name `^[a-z0-9][a-z0-9-_]{0,39}$`, case-insensitive unique, max 50 skills, description <=200 chars, body <=16384 chars; whole-save writes are atomic and validation failures arrive as non-terminal `{type:"status"}` messages that never interrupt a run.
- Agent tools (in both plan and agent-loop catalogs): `list_skills` (no args) reads the catalog, `load_skill {name}` loads one skill by name; `load_skill` returns the body immediately to the agent in the current run, and both tools emit host→panel events (`skills` / `skill`).
- Host actions/payloads: `skillsGet` (request the catalog), `skillsSave {skills}` (whole-array save), `skillLoad {name}` (load one skill); host→panel `{type:"skills", skills, loaded}` sent at startup/navigation/after saves/on request and `{type:"skill", sid, name, description, body, status, note}` sent on load; both are informational and never finish a live turn.
- Settings editor + Load: Settings → Skills adds/edits/deletes skills with a full-array save via `skillsSave`; each row has a Load button that posts `skillLoad`.
- `.skillcard`: the panel renders a distinct `.skillcard` for the loaded skill body (collapsible, markdown-rendered).
- `/skills`: lists skills in chat with loaded markers. `/skills` is a reserved built-in in `ForgeCommands`, so it appears in the command-palette roster and cannot be overridden by a custom command.
- Loaded-section next-run behavior: loaded names persist per session at `%APPDATA%\Forge\agent\<safe-sid>.skills.json`; `ForgeSkills.LoadedSection(sid)` folds loaded skills into the system prompt (cap 8192 chars) on the next run. Loaded skills are prompt context, not executable code or tool grants; there are no bundled resource files and no invocation arguments beyond the name.

### Tool discovery

On-demand tool search (the Kilo analogue is the tool catalog discovery for large MCP tool sets). The catalog is the live local built-in + MCP tool list — no remote registry.

- Agent tools (in both plan and agent-loop catalogs): `search_tools {query, limit?}` searches the catalog, `describe_tool {name}` describes one tool by name. Both are read-only introspection: no approval gate, `SeenTools` recorded, never throws into the loop.
- Host actions/payloads: `toolsCatalog {query, limit}` → `{type:"toolsCatalog", query, limit, tools}` and `toolDescribe {name}` → `{type:"toolDescribe", name, tool}`; unknown names and errors arrive as non-terminal `{type:"status"}` messages, never `answer`.
- Settings → Tools browser: debounced search posts `toolsCatalog`, a query/limit echo drops stale replies, each row shows a policy badge plus a schema expander with escaped JSON; 100-row display cap.
- `/tools`: opens the Tools browser when typed in chat. `/tools` is reserved in `ForgeCommands` and panel-owned, so it appears in the command-palette roster and cannot be overridden by a custom command.
- `toolsCatalog` / `toolDescribe` are informational (`INFORMATIONAL_TYPES`) and never finish a live turn.
- Policy caveat: policy editing stays in the existing tool-policy UI; the browser is read-only for policy unless integration was feasible.

### @-mentions

Typing `@` opens the file picker: open SolidWorks documents first, then the active document's folder and one level of subfolders, filtered by the query and capped at 50 rows; `Enter`/`Tab` accepts, arrows move, `Esc` closes. Picking adds a chip under the composer (removable with `✕`). On send, chips still named in the text are posted as `paths`.

### CAD context and paste-to-attach

`/init` asks the host to capture the active SolidWorks document (version, part/assembly/drawing, open-document count, path). The host writes `%APPDATA%\Forge\agent\<sid>.cadctx.json` (`McpBuild.SetCadContext` / `CadCtxPath`) and folds the summary into the agent system message as "CAD context for this session: …". With no document open it reports that context is unavailable.

You can also paste files directly into the composer (`pasteAttach` → `ApplyPasteAttach`): file data is base64-decoded to a temp folder (`%TEMP%\Forge-paste`), capped at **10 MB per file and the first 3 files**; already-existing file paths are attached directly. The attached file doubles as the input for compare-class prompts.

### Settings cog

`⚙` opens Settings: provider dropdown; API-key row (hidden for Ollama, shown only when no key is stored); **Custom providers** (slug/label/kind/URL, headers with `{env:VAR}`); **Custom models** per slug; **Auto-compact** with `Compact at`, `Reserved tokens`, `Tail turns`; **Work style** (Review-first / High-autonomy); **Reasoning** display mode (Expanded/Preview/Headline) plus the effort row in the model picker; **Auto-approve** (master + read/build/destructive, always-allowed and denied lists); **Per-tool policy** dropdowns (explicit entries beat glob rules); **MCP servers** (add/edit/start/stop/enable/timeout/log/ping/OAuth sign-in, with env/cwd/headers/watchPaths/alwaysAllow/disabledTools/oauth + auth-status badge); **Notifications** toggle for OS toasts; theme toggle (follows OS by default); and a usage-analytics toggle labeled "Usage analytics (hosted intent + provider calls still apply; Bifrost/share paused while off)" (default off).

The toggle label is literal: turning analytics off stops only anonymous masked usage events (`Telemetry`, opt-in, default off) — Bifrost polling and `/share` are also paused while off. The remaining traffic is functional, not analytics: hosted intent parsing and cross-tool sync (`/api/intent`, `/api/act`) still apply with analytics off and send the raw prompt (secrets redacted) plus dimension names+values, feature/dependency names, selected features/dimensions, component names, centroid positions, materials, and recent prompts. Hosted/telemetry posts use `Authorization: Bearer` with the shared Forge-cloud key; your provider key is sent as `Authorization: Bearer` only to the provider endpoint you configured. The dev-only panel capture (`%TEMP%\forge-capture`, behind `FORGE_PANEL_CAPTURE=1`) writes raw prompts + model context to disk with API keys scrubbed, but component names/dimensions are NOT masked.

### CAD tool additions

Two honestly-scoped additions beyond chat transport (no invented data):

- **Body-level geometry census** — asking "what is this" with no face named returns a whole-document census (`DescribeGeometry.RunBodyCensus`): solid type, body count, volume, bounding-box extents, face-type counts (planar / cylindrical / conical / spherical / toroidal / other), and a hole count. Thread/tap classification is explicitly unavailable — the codebase has no thread/tap detection, so none is claimed.
- **Flat-pattern DXF export** — `FlatDxf` exports each sheet-metal part via `ExportToDWG2` (geometry + bend-lines flag) into `<model-dir>\Forge-Flat-DXF`, verified on disk before counting. A `BEND` layer-table entry is ensured when the exporter omits it (`EnsureBendLayer` writes only the layer definition and never remaps entities), so **bend geometry stays on layer 0 in this build and the `BEND` layer exists but is empty**.

### Notifications

Windows balloon toasts (`NotifyIcon.ShowBalloonTip`) fire for approval-card arrival, run done/failed and interrupts, and Bifrost/teammate events. The Settings → `Notifications` toggle persists to `config.json` `"notify"` and defaults to ON when absent.

## Troubleshooting

- **No models list for an Anthropic-wire endpoint.** Only `openai-compatible` providers expose a live `/models` list. Anthropic and custom providers of kind `anthropic` show a single fixed model ("One fixed model on this provider — nothing to load"). Set the model id in `config.json` or register it under Custom models.
- **"Local storage is full" history warning.** The panel is keeping chats in memory for this session only; nothing was lost. Free browser storage or delete an old chat from history and saving resumes automatically. Older turns, then whole chats, are dropped before this point, and thinking blocks are stripped first.
- **MCP project scope surprises.** With a SolidWorks document open, MCP server edits are saved per assembly under `%APPDATA%\Forge\mcp-projects\<hash>.json` and merged over the global `mcp.json`; with no document open, edits go to the global file. If a server you added "disappears", open the same document again (or check the global file). Changing `watchPaths` triggers requires the server to be enabled.
- **MCP server won't start.** A disabled server reports its name and asks you to re-enable it in Settings → MCP servers. Stdio stderr is captured in the bounded server log (per-server `mcpLog` viewer); chat shows only curated error text. Timeouts default to 300 s stdio / 15 s HTTP with a 1 s config minimum; the initialize handshake gets 60 s when the configured value is ≤ 30 s.
- **Panel never appears** — see the Smart App Control note under Install.

### Harness gate (dev-only)

The test harness is opt-in and off by default: set `FORGE_HARNESS=1` (or `true`) to enable it. Leave it unset for normal use. When enabled, requests are capped at 64 KB, `assemblyPath` must exist with a SolidWorks part/assembly/drawing extension, and all result/screenshot/output paths must stay under `%TEMP%\forge-harness\`; the repair-explode diagnostic is also gated by the same flag and capped at 50 MB. Bifrost teammate/board cursors are persisted per project under `%APPDATA%\Forge\agent\` so a restart does not replay old events.
