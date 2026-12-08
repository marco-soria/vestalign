# Runbook: regenerate and review the context catalog (ADR-0010)

The context paragraph under a recommendation's Summary comes from
`src/backend/VestAlign.Infrastructure/Narrative/context-catalog.json`: five paragraphs, one per asset class of the
primary pick plus `None`, written offline by a local model and reviewed by the author. The Api never runs a model.

## When
- The tests fail with a prompt version mismatch (`ContextPrompt.Version` changed) or a missing key (a new
  `AssetClass` value), or the validator now rejects a shipped paragraph.
- A paragraph is wrong or out of date. A wording fix alone does not need a new draft: edit it (step 4).

## Requirements
- Docker Desktop with at least about 8 GB of memory for containers (`docker info` → Total Memory): the model is a 7B
  Q4 model.
- About 5 GB of disk in the `vestalign-ollama-data` volume. The first `-WithAi` start pulls `qwen2.5:7b` (about
  4.7 GB) and `nomic-embed-text:v1.5` (about 274 MB); later starts reuse them. Never remove the volume to "clean up".

## Steps
1. Start Aspire with the local models:
   ```powershell
   pwsh scripts/dev-session.ps1 -StartAspire -WithAi
   ```
2. Start `context-catalog-tool` from the dashboard (explicit start), or:
   ```powershell
   aspire resource context-catalog-tool start --apphost src/backend/VestAlign.AppHost --non-interactive
   ```
   The tool first checks the local model's digest against the pinned one in
   `tools/VestAlign.ContextCatalogTool/Program.cs` and stops if they differ. For each key it makes up to three
   attempts (temperatures 0.2, 0.5, 0.8); a retry names the broken rule codes, never the rejected text.
3. Read the tool's console (dashboard logs or `aspire logs context-catalog-tool`): one line per key with the attempt
   that passed and the rule codes of rejected attempts, then `Draft version N: k of 5 keys, f failed`. It prints no
   paragraph text. Exit code 1 means a key failed all three attempts: do not loosen the validator; decide (prompt,
   model) and record the decision. The draft has `reviewedOn: null`, and the Api serves nothing from a draft.
4. Review every paragraph in the file for facts; the validator cannot check them. The author may edit or replace a
   paragraph. Keep `model` and `modelDigest` unchanged: the label says the text was written by that model and
   reviewed, and where needed edited, by the author.
5. Check every paragraph, edited or not, against the validator the Api uses. The gate test does this once
   `reviewedOn` is set:
   ```powershell
   dotnet test --project tests/VestAlign.Infrastructure.UnitTests -- --filter-class "*EmbeddedContextCatalogTests"
   ```
   Before that, run the draft through `EmbeddedContextCatalog.CreateValidator()` (for example from a short file-based
   app with `#:project` on `VestAlign.Infrastructure`).
6. Only on the author's explicit OK, set `"reviewedOn": "yyyy-MM-dd"` and commit
   (`feat: mark the context catalog as reviewed`). Record in the decisions delta which keys were edited.
7. Restart the Api and check the startup line
   `Context catalog: version N, 5 entries, 0 dropped, reviewed yyyy-MM-dd`; `compose-smoke.ps1` checks the same line.
8. `pwsh scripts/dev-session.ps1 -Stop`.

## Changing the model
Pin the new tag and its 64-character manifest digest in `tools/VestAlign.ContextCatalogTool/Program.cs` and
`AiSettings.ContextModelName` in the AppHost, update the AppHost test, check the license (Apache-2.0 or MIT) and the
size, and regenerate all five keys: one model writes the whole catalog. Remove the old model from the volume with
`docker exec <ollama container> ollama rm <tag>`.
