# ADR-0010: Precomputed context paragraph

- Status: Accepted
- Date: 2026-12-08
- Supersedes in part: baseline section 6 (the runtime `IContextNarrator` with a background worker). Amends ADR-0002
  (its third decision bullet). Follows FinGuard ADR-0023 (ideas copied and adapted, never the code). Records VA-D-347
  to VA-D-366.

## Context
ADR-0002 allows one optional context paragraph written by a model next to the deterministic template narrative. The
joint VPS has no room and no permission for a model container (contract row 12, VA-AR-004), and a hosted API would
need a key. The model's input is a closed set of enum values, so every paragraph can be written in advance, checked
and reviewed like any other text in the repo.

Generation showed what the input must not contain (Brief #20, owner decisions):
- Keyed by profile × asset class (20 keys), the paragraphs tied a profile to holdings ("a profile that accepts only
  small ups and downs … typically holds equities"). That is a suitability claim by a model, which ADR-0002 forbids,
  and several keys could not occur.
- Given the profile name and told not to write it, a 3.8B model repeated it in 59 of 60 attempts.

## Decision
1. **Catalog only.** A versioned JSON catalog, `src/backend/VestAlign.Infrastructure/Narrative/context-catalog.json`,
   is embedded in the Api. No runtime model path exists in any environment; the Api holds no model client, no key and
   no extra memory. The paragraph is read from the current catalog on every read of a recommendation, not stored in
   its snapshot.
2. **Key = asset class of the primary pick, or `None`.** Five keys (`Cash`, `FixedIncome`, `MultiAsset`, `Equity`,
   `None`), derived from the enum. The profile is never part of the key or the prompt; it stays in the template.
3. **Prompt (version 4).** Fixed instructions plus one fixed, factual description per key, true for this catalog
   (for example `Cash`: "money market funds, which hold very short-term, high-quality debt"). The paragraph is general
   education: how this kind of fund tends to behave over time, its main trade-off and why the time horizon matters.
   Neutral, third person, no imperatives, no advice, never investors, people or who it suits. No answers, scores,
   tickers, fund names, profile names or prospectus text reach the model. A wording change raises the version.
4. **Validator (`ContextParagraphValidator`, one source for the tool and the Api).** One paragraph, 2–4 sentences,
   200–700 characters; no digits or `%`; no ticker (whole word, case-sensitive) or fund name (full name,
   case-insensitive) of the embedded instrument manifest; not `Vanguard`; no profile word by stem (`conservativ`,
   `moderat`, `aggressiv`), `balanced` or `risk level`; no markup or URL; no advice word (`should`, `recommend`, `buy`,
   `sell`, `guarantee`, `guaranteed`, `suitable`, `suitability`, `appropriate`, `ideal`, `aligns`, `attractive`,
   `prefer`, `prefers`, `preferred`); not `investor` or `investors`. It returns stable rule codes, never text.
5. **Generator.** `tools/VestAlign.ContextCatalogTool`, development only, started from the Aspire dashboard under
   `-WithAi`. One pinned model, `qwen2.5:7b` (Apache-2.0, about 4.7 GB, manifest digest
   `845dbda0ea48ed749caafd9e6037047aa19acfcfd82e704d7ca97d631a0b697e`), checked by digest before any call. Up to three
   attempts per key at temperatures 0.2, 0.5 and 0.8; a retry adds one fixed note per broken rule code, never the
   rejected text. It writes a draft with `reviewedOn: null` and prints keys, attempts and rule codes only. CI compiles
   it and never runs it; nothing references it.
6. **Review.** The author reviews every paragraph for facts, which the validator cannot check, and may edit or replace
   a paragraph; an edited paragraph must still pass the validator. `reviewedOn` is set only on the author's explicit
   OK. `main` holds only a reviewed catalog: a unit test requires `reviewedOn`, the current prompt version, all five
   keys and nothing dropped.
7. **Loading never throws.** A missing or unreadable file gives an empty catalog; a draft or an older prompt version
   serves nothing; an invalid or repeated entry is dropped (both copies of a repeated key) and counted. A missing key
   gives `context: null`, the template alone.
8. **Response and label.** `narrative.context` is `null` or `{ text, model, catalogVersion, reviewedOn }`. The SPA
   shows it under the Summary as plain text with the label "Context written offline by an AI model ({model}) and
   reviewed, and where needed edited, by the author. It contains no figures, fund names or advice; everything above
   comes from fixed rules."
9. **Startup log.** `Context catalog: version {v}, {n} entries, {d} dropped, reviewed {date}`, never the text;
   `compose-smoke.ps1` requires five entries, none dropped and a review date.

## Consequences
- The deployed Api shows a model-written paragraph with no model, key or memory cost; the git diff of the catalog is
  its review record.
- The paragraph is the same for every recommendation with the same primary asset class. It carries no figures and no
  statement about the user, so nothing is lost.
- A new asset class, a prompt change or a validator change that rejects a shipped paragraph fails the tests until a
  new catalog is generated and reviewed.
- The label states that the author may have edited the text, so a reader never takes an edited paragraph as raw model
  output.

## Alternatives considered
- **A runtime provider for local runs** next to the catalog: two paths to test and no value.
- **Profile × asset class (20 keys)** or profile × horizon (24 keys): ties profiles to holdings (rejected after the
  first draft) or repeats what the template already says.
- **Serving drafts** with a different label (FinGuard ADR-0023 needed it): `main` only ever holds a reviewed catalog.
- **A model per entry** to mix a fallback model into one catalog: rejected; one model writes the whole catalog.
- **`phi4-mini:3.8b`** (MIT, 2.5 GB): could not write the `MultiAsset` key within three attempts on prompt v3;
  replaced.
- **A hosted API**: needs a key.
- **Storing the catalog version per recommendation**: overhead for an educational paragraph.
