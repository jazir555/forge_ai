# OpenCode Zen provider plugin for Kilo Code

Registers a keyless **OpenCode Zen** provider (`opencode-zen`) so its free
models show up in Kilo's model picker / provider menu — with **no Kilo core
changes**, so Kilo updates can't break it.

- Transport: Kilo's built-in OpenAI-compatible client → `https://opencode.ai/zen/v1`
  with the literal `public` bearer (the documented keyless route, same one the
  Forge panel uses).
- Model ids are the gateway's **bare** ids (e.g. `deepseek-v4.1-flash-free`).
  The `opencode/<id>` prefixed form is CLI-only; the HTTPS endpoint rejects it
  with HTTP 400.
- At startup the plugin fetches the live catalog (`/v1/models`, 8 s timeout),
  keeps the free chat models (`*-free`), and injects them. Offline or on any
  failure it falls back to a baked-in snapshot of the free tier (8 chat models,
  captured 2026-12-02). Paid/`decision`-type models are never included.
- Existing user config always wins: a user-defined `provider["opencode-zen"]`
  keeps its name/options/models (the plugin only fills gaps), and an explicit
  `null` entry (delete sentinel) is left alone.

## Install

Copy one file (auto-discovered, no config edit needed):

```
<kilo-config-dir>/plugin/opencode-zen.ts
```

Concrete paths:

- Windows: `%USERPROFILE%\.config\kilo\plugin\opencode-zen.ts`
- macOS/Linux: `~/.config/kilo/plugin/opencode-zen.ts`

Then restart Kilo (or reload the window). `OpenCode Zen` appears in the
provider menu with the free models.

Alternative: reference it explicitly from `kilo.jsonc` / `kilo.json`:

```jsonc
{
  "plugin": ["./plugin/opencode-zen.ts"],
}
```

(path resolved relative to the config file that declares it).

## Verify

1. Open the model picker → provider menu → `OpenCode Zen` is listed.
2. Its models carry names like `DeepSeek V4.1 Flash Free`.
3. Send a prompt with one selected — first byte arrives in seconds; the free
   tier is quota-limited, so an HTTP 429 means "quota exhausted", not a bug.
4. Startup log contains one of:
   - `[opencode-zen] provider ready (N free models, live catalog)`, or
   - `[opencode-zen] provider ready (8 free models, snapshot)` when offline.

## Files

- `opencode-zen.ts` — the plugin (zero dependencies, v1 server API:
  `export default { id, server }`, single `config` hook).
