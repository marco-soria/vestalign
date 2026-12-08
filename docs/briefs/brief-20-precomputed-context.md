# Brief #20 — Precomputed context paragraph: an offline, reviewed catalog next to the template narrative

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`; `git -C $env:TEMP\finguard-ref pull --ff-only` (read-only reference).
2. `claude` → `Read docs/briefs/brief-20-precomputed-context.md and execute it. Present your plan first and wait for my approval.`
3. Task 6 pulls a chat model and runs it locally: Claude Code asks the owner first. Task 7 needs the owner's review.

| Item | Value |
| --- | --- |
| Branch | `feat/precomputed-context` |
| PR title (exact, becomes the squash commit) | `feat: add a reviewed, precomputed context paragraph to the recommendation narrative` |
| Phase | 4 Narrative (second and last brief; closes Phase 4) |

---

## Goal
The narrative gains the one optional context paragraph of ADR-0002, written offline by a local model, validated,
reviewed by the owner and shipped as data. The Api never runs a model, holds no key and adds no memory (VA-D-275,
contract row 12 / VA-AR-004). This follows FinGuard ADR-0023 (copy and adapt the ideas, never reference the code).

## Context
- Binding: ADR-0002 (input = fixed facts only; validator; template always exists), ADR-0009 (offline-tool pattern),
  `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (newest delta up to the #19 entries), baseline section 6.
- Built in #19: `TemplateNarrator`, `NarrativeTemplates.V1`, `RecommendationResponse.narrative` with `context: null`,
  the Summary block. Built in #17: the development-only tool pattern under `/tools/`, Aspire `-WithAi` with Ollama
  (`VestAlign:Ai:Enabled`), `Microsoft.Extensions.AI` over OllamaSharp, architecture tests that keep model packages out
  of the Api.
- Reference: FinGuard ADR-0023, D-475 to D-480 (catalog provider, keys derived from rules, validator at build time,
  provenance label, draft vs reviewed, startup log checked by compose-smoke) in `$env:TEMP\finguard-ref`.
- Baseline section 6 still describes a runtime `IContextNarrator` with a background worker. That is superseded here.

### Planning decisions (record them in the delta)
| Topic | Decision | Rejected |
| --- | --- | --- |
| Mechanism | **Catalog only.** A versioned JSON catalog embedded in the Api's application layer; no runtime model path exists in any environment. New **ADR-0010** "Precomputed context paragraph" supersedes the runtime part of baseline section 6; ADR-0002 gets an amendment pointing to it | A runtime provider for local runs (two paths to test, no value) |
| Key | `(ProfileLevel, AssetClass of the primary pick or None)`: 4 × 5 = **20 keys**, all required. Inputs are enums only, so the prompt has no user text and no injection surface | Profile only (too generic); profile × horizon (24 keys, horizon already in the template) |
| Prompt input | Profile name and asset-class name in words (labels equal to the SPA's), never answers, scores, tickers, fund names or prospectus text | |
| Output rules (validator) | One paragraph, no line breaks; 2–4 sentences; 200–700 characters; no digits or `%`; no tickers or fund names of the catalog; no profile or risk-level words (`Conservative`, `Moderate`, `Balanced`, `Aggressive`, `risk level`); no markup or URLs (`<`, `>`, `*`, `#`, `` ` ``, `[`, `]`, `http`); no advice words (`should`, `recommend`, `buy`, `sell`, `guarantee`, `guaranteed`, case-insensitive, whole words) | |
| Catalog shape | `version`, `promptVersion`, `model`, `modelDigest`, `generatedOn`, `reviewedOn`, `entries` (`profile`, `assetClass`, `text`). Loading never throws; an invalid or repeated entry is dropped; a missing key gives `context: null` (template only) | |
| Review gate | `main` only holds a **reviewed** catalog: a unit test requires `reviewedOn` set, all 20 keys present, every entry valid and `promptVersion` equal to the code's. The owner may edit a paragraph during review; the validator still applies | Serving drafts (FinGuard D-477 needed it for Azure history; VestAlign does not) |
| Not in the snapshot | The context is read from the current catalog on every read (like the exploration results), not frozen in the recommendation. The response carries the catalog `version` | Storing a catalog version per recommendation (overhead for an educational paragraph) |
| Response | `narrative.context`: `null` or `{ text, model, catalogVersion, reviewedOn }` | A bare string |
| Label (SPA, exact) | "Context written offline by an AI model ({model}) and reviewed by the author. It contains no figures, fund names or advice; everything above comes from fixed rules." | Hiding that a model wrote it |
| Startup log | `Context catalog: version {v}, {n} entries, {d} dropped, reviewed {date}` (no text); compose-smoke checks the line | |
| Generator | Development-only console `tools/VestAlign.ContextCatalogTool`, Aspire resource with explicit start under `-WithAi`, `IChatClient` (Microsoft.Extensions.AI over OllamaSharp), temperature 0.2, up to 3 attempts per key until the validator accepts, writes a draft with `reviewedOn: null`. Reuses the Api's prompt builder and validator (one source). CI compiles it, never runs it | Calling a hosted API (keys) |
| Model | Chosen at execution: an instruct model on Ollama with a permissive license (Apache-2.0 or MIT), that runs on the owner's PC in ≤ 8 GB RAM, pinned by digest. Report the license link, size and digest; ask before pulling | |

## Environment rules
Never push; `-Snapshot` first, `-Stop` last; pnpm only; the model runs only through `-StartAspire -WithAi` on the
owner's machine; no paragraph text in logs; no key anywhere; no model in tests or CI.

## Tasks
1. **Branch** `feat/precomputed-context`; commit this brief (`docs: add Brief #20`).
2. **Application:** `ContextPrompt` (version 1, builds the prompt from the two enums), `ContextParagraphValidator`,
   `ContextCatalog` model and loader port, key derivation (20 keys); `TemplateNarrator` result gets the context from
   the catalog by key; response shape as above.
3. **Infrastructure/Api:** embedded catalog file (`samples/` is not the place: it ships with the code; follow the
   existing embedded-resource pattern), loader that never throws, startup log line, DI; OpenAPI updated.
4. **Tool:** `tools/VestAlign.ContextCatalogTool`, AppHost resource under `VestAlign:Ai:Enabled`, `dev-session.ps1`
   documentation; architecture tests: the Api's `deps.json` still has no model package; nothing references the tool.
5. **SPA:** render the context paragraph under the Summary as plain text with the label; nothing when null; both
   themes.
6. **Generate (owner confirms first):** pull the model, run the tool, commit the draft catalog
   (`feat: add the generated context catalog draft`). Report all 20 paragraphs in the chat, grouped by profile.
7. **Review (owner):** wait for the owner's approval or edits; apply edits, set `reviewedOn` to the owner's date,
   commit (`feat: mark the context catalog as reviewed`). Do not set `reviewedOn` without the owner's explicit OK.
8. **Docs (Phase 4 close-out):** ADR-0010, ADR-0002 amendment, baseline section 6 and roadmap, `docs/runbooks/`
   entry on regenerating and reviewing the catalog, README status.

## Acceptance criteria
- [ ] Validator unit tests: each rule rejects a crafted bad example and accepts a good one; tickers and fund names come
      from the embedded instrument manifest, not a hand list.
- [ ] Catalog tests: 20 keys derived from the enums, all present, all valid, `promptVersion` current, `reviewedOn` set.
- [ ] Loader: missing file, invalid JSON, invalid entry, repeated key → no exception; entries dropped and counted.
- [ ] A recommendation with no primary pick uses the `None` key; every golden narrative of #19 still matches, now with
      the expected context present.
- [ ] Prompt contains only the two labels and fixed instructions (golden prompt test); no user data can reach it.
- [ ] compose-smoke checks the startup line; the Api has no model package; CI never runs the tool.
- [ ] Build 0 warnings; all suites green; E2E twice (the summary shows the label); `-Stop` → "Still running: none".

## Tests
- **Unit:** validator, key derivation, catalog completeness and review gate, loader failures, prompt golden, narrator
  with and without context.
- **Integration:** GET/POST recommendation carry the context object; ownership isolation unchanged.
- **Architecture:** model packages only in the tools; the tool not referenced.
- **SPA (Vitest):** context paragraph and label, text-only rendering, null context.
- **E2E:** the label and a non-empty paragraph appear under the summary.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0002, ADR-0009. English everywhere.

## Out of scope
Any runtime model or hosted API, per-user paragraphs, translations, exporting the narrative, Phase 5 hardening (#21).

## Commit plan (no push)
1. `docs: add Brief #20`
2. `feat: add the context prompt, validator and catalog loader`
3. `feat: add the context paragraph to the narrative and the summary`
4. `feat: add the development context catalog tool`
5. `feat: add the generated context catalog draft`
6. `feat: mark the context catalog as reviewed` (after the owner's OK)
7. `docs: add ADR-0010 and close Phase 4`
8. `docs: add Brief #20 decisions delta` (last; include the planning decisions above, IDs after the #19 delta)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, model name, license and digest, two example
paragraphs, E2E twice. Title exactly as in the header.

## Report back
Plan versus result, deviations, the generation report (attempts per key, any rejection reasons), Close-out block with
the owner's commands (push, `gh pr create` with the exact title and body file, then
`git switch main; git pull --ff-only; git branch -D feat/precomputed-context`), and the Decisions delta already
committed.
