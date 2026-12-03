import type { Plugin } from "@kilocode/plugin"

/**
 * kilocode-plugin-opencode-zen
 *
 * Registers the keyless OpenCode Zen provider ("opencode-zen") so its free
 * models show up in Kilo's model picker / provider menu — with no Kilo core
 * changes, so Kilo updates can't break it.
 *
 * Transport is Kilo's built-in OpenAI-compatible client pointed at the Zen
 * gateway with the literal `public` bearer (the documented keyless route):
 *   options: { baseURL: "https://opencode.ai/zen/v1", apiKey: "public" }
 *
 * Model ids are the gateway's BARE ids (e.g. `deepseek-v4.1-flash-free`).
 * The `opencode/<id>` prefixed form is CLI-only — the HTTPS chat-completions
 * endpoint rejects it with HTTP 400.
 *
 * How it works (all via the supported v1 `config` hook, same pattern as the
 * built-in atomic-chat plugin):
 *   1. At startup the hook fetches the live catalog from
 *      https://opencode.ai/zen/v1/models (Bearer public, 8s timeout),
 *      keeps the free chat-completions models (`*-free`, type "chat"),
 *      and injects them under config.provider["opencode-zen"].
 *   2. If the fetch fails (offline, quota, gateway hiccup) it falls back to
 *      a baked-in snapshot of the free tier captured 2026-12-02.
 *   3. Existing user configuration always wins: a user-defined
 *      provider["opencode-zen"] keeps its name/options/models; the plugin
 *      only fills gaps. An explicit `null` entry (delete sentinel) is
 *      respected and left alone.
 *
 * Install (auto-discovered, no config edit needed):
 *   copy this file to <kilo-config-dir>/plugin/opencode-zen.ts
 *   e.g. %USERPROFILE%\.config\kilo\plugin\opencode-zen.ts
 * then restart Kilo. "OpenCode Zen" appears in the provider menu with the
 * free models (look for "Free" / "(Zen)" in their names).
 */

const PROVIDER_ID = "opencode-zen"
const PROVIDER_NAME = "OpenCode Zen"
const COMPAT_NPM = "@ai-sdk/openai-compatible"
const BASE_URL = "https://opencode.ai/zen/v1"
const MODELS_URL = "https://opencode.ai/zen/v1/models"
const PUBLIC_API_KEY = "public"
const FETCH_TIMEOUT_MS = 8000
const LOG_PREFIX = "[opencode-zen]"

/** Baked-in snapshot of the Zen free tier (chat-completions), captured 2026-12-02. */
type FallbackModel = {
  id: string
  name: string
  family: string
  context: number
  output: number
  tools: boolean
  reasoning: boolean
  temperature: boolean
  input: string[]
  outputModalities: string[]
  releaseDate: string
}

const FALLBACK_MODELS: FallbackModel[] = [
  {
    id: "deepseek-v4.1-flash-free",
    name: "DeepSeek V4.1 Flash Free",
    family: "deepseek-flash-free",
    context: 200000,
    output: 32000,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text", "image/jpeg", "image/png", "image/gif", "image/webp"],
    outputModalities: ["text"],
    releaseDate: "2026-10-17",
  },
  {
    id: "mimo-v2.6-flash-free",
    name: "MiMo-V2.6-Flash Free",
    family: "mimo-flash-free",
    context: 200000,
    output: 32000,
    tools: true,
    reasoning: true,
    temperature: true,
    input: [
      "text",
      "image/jpeg",
      "image/png",
      "image/gif",
      "image/webp",
      "image/bmp",
      "audio/mpeg",
      "audio/wav",
      "audio/flac",
      "audio/mp4",
      "audio/ogg",
      "video/mp4",
      "video/quicktime",
      "video/x-msvideo",
      "video/x-ms-wmv",
    ],
    outputModalities: ["text"],
    releaseDate: "2026-09-22",
  },
  {
    id: "iceman-free",
    name: "Iceman Free",
    family: "",
    context: 262144,
    output: 131072,
    tools: true,
    reasoning: true,
    temperature: false,
    input: ["text"],
    outputModalities: ["text"],
    releaseDate: "2026-11-06",
  },
  {
    id: "flint-40b-free",
    name: "Flint 40B Free",
    family: "flint-free",
    context: 262144,
    output: 65536,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text"],
    outputModalities: ["text"],
    releaseDate: "2026-10-21",
  },
  {
    id: "nemotron-3.5-super-vl-free",
    name: "Nemotron 3.5 Super VL Free",
    family: "nemotron-super-free",
    context: 1048576,
    output: 131072,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text", "image/jpeg", "image/png"],
    outputModalities: ["text"],
    releaseDate: "2026-10-15",
  },
  {
    id: "nemotron-3.5-lightning-free",
    name: "Nemotron 3.5 Lightning Free",
    family: "nemotron-lightning-free",
    context: 262144,
    output: 262144,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text"],
    outputModalities: ["text"],
    releaseDate: "2026-08-11",
  },
  {
    id: "hy4-flash-free",
    name: "Hy4 flash Free",
    family: "hy-flash-free",
    context: 1048576,
    output: 65536,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text", "image/jpeg", "image/png", "image/webp", "image/gif"],
    outputModalities: ["text"],
    releaseDate: "2026-11-16",
  },
  {
    id: "seaglass-alpha-free",
    name: "Seaglass Alpha Free",
    family: "",
    context: 1048576,
    output: 131072,
    tools: true,
    reasoning: true,
    temperature: true,
    input: ["text"],
    outputModalities: ["text"],
    releaseDate: "2026-11-26",
  },
]

/** Model keys must match ^[a-zA-Z0-9_-]+$ (same rule as the atomic-chat plugin). */
function sanitizeKey(id: string): string {
  return id.replace(/[^a-zA-Z0-9_-]/g, "_")
}

/** Insert guarding against two wire ids sanitizing to the same key. */
function assignModel(
  models: Record<string, Record<string, unknown>>,
  id: string,
  entry: Record<string, unknown>,
): void {
  const base = sanitizeKey(id)
  let key = base
  for (let n = 2; key in models && (models[key] as Record<string, unknown>)["id"] !== id; n++) {
    key = `${base}_${n}`
  }
  models[key] = entry
}

function positiveInt(value: unknown, fallback: number): number {
  return typeof value === "number" && Number.isFinite(value) && value > 0 ? Math.floor(value) : fallback
}

function stringList(value: unknown): string[] | undefined {
  if (!Array.isArray(value)) return undefined
  const list = value.filter((item): item is string => typeof item === "string" && item.length > 0)
  return list.length > 0 ? list : undefined
}

/** Accepts `true` or `{ supported: true }` capability shapes. */
function capable(value: unknown): boolean {
  if (value === true) return true
  if (value && typeof value === "object") return (value as { supported?: unknown }).supported === true
  return false
}

type NormalizedModel = {
  id: string
  name: string
  family: string
  context: number
  output: number
  tools: boolean
  reasoning: boolean
  temperature: boolean
  input?: string[]
  outputModalities?: string[]
  releaseDate: string
}

function normalizeLiveModel(raw: unknown): NormalizedModel | undefined {
  if (!raw || typeof raw !== "object") return undefined
  const m = raw as Record<string, unknown>
  if (typeof m["id"] !== "string" || !(m["id"] as string).endsWith("-free")) return undefined
  if (m["type"] !== undefined && m["type"] !== "chat") return undefined
  const id = m["id"] as string
  const cap = (m["capabilities"] as Record<string, unknown> | undefined) ?? {}
  const limit = (m["limit"] as Record<string, unknown> | undefined) ?? {}
  const modalities = (m["modalities"] as Record<string, unknown> | undefined) ?? {}
  return {
    id,
    name: typeof m["name"] === "string" && m["name"].length > 0 ? (m["name"] as string) : id,
    family: typeof m["family"] === "string" ? (m["family"] as string) : "",
    context: positiveInt(limit["context"], 131072),
    output: positiveInt(limit["output"], 8192),
    tools: capable(cap["tools"]),
    reasoning: capable(cap["reasoning"]),
    temperature: cap["temperature"] === true,
    input: stringList(modalities["input"]),
    outputModalities: stringList(modalities["output"]),
    releaseDate: typeof m["release_date"] === "string" ? (m["release_date"] as string) : "",
  }
}

/** Config-model entry shape consumed by Kilo's config-provider extension. */
function toConfigModel(m: NormalizedModel): Record<string, unknown> {
  const entry: Record<string, unknown> = {
    id: m.id,
    name: m.name,
    limit: { context: m.context, output: m.output },
    tool_call: m.tools,
    reasoning: m.reasoning,
    temperature: m.temperature,
    cost: { input: 0, output: 0 },
    status: "active",
  }
  if (m.family) entry["family"] = m.family
  if (m.releaseDate) entry["release_date"] = m.releaseDate
  if (m.input || m.outputModalities) {
    entry["modalities"] = {
      input: m.input ?? ["text"],
      output: m.outputModalities ?? ["text"],
    }
  }
  return entry
}

function fallbackModels(): Record<string, Record<string, unknown>> {
  const models: Record<string, Record<string, unknown>> = {}
  for (const f of FALLBACK_MODELS) {
    assignModel(models, f.id, toConfigModel({
      id: f.id,
      name: f.name,
      family: f.family,
      context: f.context,
      output: f.output,
      tools: f.tools,
      reasoning: f.reasoning,
      temperature: f.temperature,
      input: f.input,
      outputModalities: f.outputModalities,
      releaseDate: f.releaseDate,
    }))
  }
  return models
}

async function fetchLiveModels(): Promise<Record<string, Record<string, unknown>>> {
  if (typeof fetch !== "function") throw new Error("fetch is not available in this runtime")
  const signal =
    typeof AbortSignal !== "undefined" && typeof AbortSignal.timeout === "function"
      ? AbortSignal.timeout(FETCH_TIMEOUT_MS)
      : undefined
  const res = await fetch(MODELS_URL, {
    headers: { authorization: `Bearer ${PUBLIC_API_KEY}`, accept: "application/json" },
    ...(signal ? { signal } : {}),
  })
  if (!res.ok) throw new Error(`zen models endpoint returned HTTP ${res.status}`)
  const payload = (await res.json()) as unknown
  const list = Array.isArray(payload)
    ? payload
    : payload && typeof payload === "object" && Array.isArray((payload as { data?: unknown }).data)
      ? ((payload as { data: unknown[] }).data as unknown[])
      : []
  const models: Record<string, Record<string, unknown>> = {}
  for (const raw of list) {
    const m = normalizeLiveModel(raw)
    if (!m) continue
    assignModel(models, m.id, toConfigModel(m))
  }
  if (Object.keys(models).length === 0) throw new Error("zen catalog returned no free chat models")
  return models
}

async function loadModels(): Promise<{ models: Record<string, Record<string, unknown>>; live: boolean }> {
  try {
    return { models: await fetchLiveModels(), live: true }
  } catch (err) {
    console.warn(`${LOG_PREFIX} live catalog unreachable (${err instanceof Error ? err.message : String(err)}); using baked-in free-tier snapshot`)
    return { models: fallbackModels(), live: false }
  }
}

async function configureZenProvider(cfg: Record<string, unknown>): Promise<void> {
  const { models, live } = await loadModels()
  const count = Object.keys(models).length
  if (cfg["provider"] === undefined || cfg["provider"] === null) {
    cfg["provider"] = {}
  }
  const table = cfg["provider"]
  if (!table || typeof table !== "object" || Array.isArray(table)) return
  const providers = table as Record<string, unknown>
  const current = providers[PROVIDER_ID]
  if (current === null) {
    console.warn(`${LOG_PREFIX} provider entry is null (user delete sentinel) — leaving it alone`)
    return
  }
  if (current === undefined) {
    providers[PROVIDER_ID] = {
      npm: COMPAT_NPM,
      name: PROVIDER_NAME,
      options: { baseURL: BASE_URL, apiKey: PUBLIC_API_KEY },
      models,
    }
  } else {
    if (typeof current !== "object" || Array.isArray(current)) return
    const entry = current as Record<string, unknown>
    if (typeof entry["npm"] !== "string" || !(entry["npm"] as string)) entry["npm"] = COMPAT_NPM
    if (typeof entry["name"] !== "string" || !(entry["name"] as string)) entry["name"] = PROVIDER_NAME
    const opts = entry["options"]
    if (opts === undefined || opts === null) {
      entry["options"] = { baseURL: BASE_URL, apiKey: PUBLIC_API_KEY }
    } else if (opts && typeof opts === "object" && !Array.isArray(opts)) {
      const o = opts as Record<string, unknown>
      if (o["baseURL"] === undefined) o["baseURL"] = BASE_URL
      if (o["apiKey"] === undefined) o["apiKey"] = PUBLIC_API_KEY
    }
    const existing = entry["models"]
    if (existing === undefined || existing === null) {
      entry["models"] = { ...models }
    } else if (existing && typeof existing === "object" && !Array.isArray(existing)) {
      const target = existing as Record<string, unknown>
      for (const [key, model] of Object.entries(models)) {
        if (!(key in target)) target[key] = model
      }
    }
  }
  console.warn(`${LOG_PREFIX} provider ready (${count} free models, ${live ? "live catalog" : "snapshot"})`)
}

const OpenCodeZen: Plugin = async () => {
  return {
    config: async (cfg) => {
      try {
        if (!cfg || typeof cfg !== "object") return
        if (Object.isFrozen(cfg) || Object.isSealed(cfg)) {
          console.warn(`${LOG_PREFIX} config object is frozen/sealed — cannot register provider`)
          return
        }
        await configureZenProvider(cfg as Record<string, unknown>)
      } catch (err) {
        // Never break startup: a provider plugin must fail open.
        console.warn(`${LOG_PREFIX} setup failed (${err instanceof Error ? err.message : String(err)})`)
      }
    },
  }
}

export default { id: PROVIDER_ID, server: OpenCodeZen }
