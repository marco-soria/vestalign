# Brief #12 — Prospectus ingestion: fetch or upload, extract, split into N-1A sections

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-12-prospectus-ingestion.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/prospectus-ingestion` |
| PR title (exact, becomes the squash commit) | `feat: ingest summary prospectuses into sections with a guarded fetch and admin upload` |
| Phase | 2 Instruments |

---

## Goal
A catalog admin can ingest an instrument's summary prospectus, either fetched from the manifest URL on the one
allow-listed host or uploaded as a PDF. VestAlign extracts the text, splits it into the standard Form N-1A summary
sections, and stores the sections with the document hash. Re-ingesting the same document changes nothing. This is the
source for the deterministic citations in Phase 3 (#15) and the offline embeddings in Phase 3b (#17).

## Context
- Binding: ADR-0007 (with its amendments), ADR-0009 (chunk ids use the document hash), `docs/planning-baseline.md`
  section 4, `AGENTS.md`, `.claude/rules/*`, `docs/decisions.md` (VA-D-011, VA-R-002, VA-R-003, VA-D-034 PdfPig,
  VA-AR-002 10 MB, Brief #11 delta: URL validation and the allow-listed host).
- Real files: `https://personal1.vanguard.com/pub/Pdf/sp<fundId>.pdf` (about 110 KB for VTI on 2026-12-05). Never
  commit Vanguard PDFs or their text (ADR-0007).
- Planning decisions for this brief (record them in the delta):
  - **The PDF is not stored**, only its SHA-256, page count, source and the extracted sections (it can be fetched again;
    smaller database; fewer rights questions).
  - **One current document per instrument.** A new hash becomes current; older documents and their sections are kept
    (citations in recommendation snapshots may point to them) and marked not current.
  - **The fetch URL always comes from the instrument**, never from the request. The request names a ticker only.
  - **SSRF defense in depth:** https only, host exactly `personal1.vanguard.com`, no redirects followed, every resolved
    IP must be public (connect-time check), 30 s timeout, streamed with a 10 MB cap, `application/pdf` and `%PDF-`
    magic bytes required.
  - **Missing sections do not fail an ingestion**; they are reported. `Investment Objective` and `Principal Risks` are
    the ones citations need; their absence is a warning code `Prospectus.CitationSectionMissing`.
  - **Section text is admin-only in this brief.** Public excerpts arrive with citations (#15), with a length limit.
  - **No bulk endpoint** (a long request would hit proxy timeouts on the VPS): a local script calls the single fetch
    endpoint per ticker with a one-second pause between calls.

## Environment rules
Never push; versions only from CPM (`PdfPig` is there, VA-D-034); `-Snapshot` first, `-Stop` last. Calls to
Vanguard only from the manual check in task 7, at most the three tickers listed, never from tests or CI.

## Tasks

### 1. Branch
`git switch -c feat/prospectus-ingestion`; commit this brief (`docs: add Brief #12`) unless it is already on `main`.

### 2. Domain (`VestAlign.Domain/Prospectuses/`)
- `SectionKind`: `InvestmentObjective`, `FeesAndExpenses`, `PortfolioTurnover`, `PrincipalInvestmentStrategies`,
  `PrincipalRisks`, `Performance`, `InvestmentAdvisor`, `PortfolioManagers`, `PurchaseAndSale`, `TaxInformation`,
  `FinancialIntermediaries`.
- `DocumentHash` (SHA-256 hex), `ProspectusSource` (`Fetched` + URL, or `Uploaded`).
- `ProspectusDocument` aggregate: instrument id, hash, source, page count, ingested at, `IsCurrent`, sections
  (kind, ordinal, text). Invariants: at most one section per kind, non-empty text, text length limit per section
  (e.g. 20 000 characters; longer → truncated and flagged).
- `SectionSplitter` (pure): input = page texts; output = sections found, missing kinds, warnings. Heading matching is
  case-insensitive at line start, tolerant to known variants (for example "Portfolio Manager", "Portfolio Managers";
  "Performance" / "Annual Total Returns"; "Purchase and Sale of Fund Shares"; "Payments to Financial Intermediaries").
  Text before the first heading is ignored. The heading table lives in one place.

### 3. Application (`Features/Prospectuses/`)
- Ports: `IProspectusRepository`, `IProspectusReadService`, `IPdfTextExtractor` (bytes → page texts),
  `IProspectusFetcher` (instrument → bytes or an error).
- `IngestProspectus` (command, two entry points: `FromSource(ticker)` and `FromUpload(ticker, stream)`): resolve the
  instrument (404 `Instrument.NotFound`), get bytes, hash, if the hash equals the current document → `Unchanged`;
  else extract, split, store as current, mark the previous one not current → `Created`. Result: document id, hash
  prefix, page count, sections found, missing kinds, warnings, status.
- `GetProspectus` (current document metadata + section list with kind and length) and `GetProspectusSection` (text).

### 4. Infrastructure
- `PdfPigTextExtractor` (per page, reading order; report the extractor you choose).
- `VanguardProspectusFetcher`: named `HttpClient` with the standard resilience handler, `AllowAutoRedirect = false`,
  connect-time check that rejects private, loopback, link-local and unique-local addresses, all the rules from the
  planning decisions. Errors: `Prospectus.HostNotAllowed`, `Prospectus.RedirectRejected`, `Prospectus.TooLarge`,
  `Prospectus.NotPdf`, `Prospectus.SourceUnavailable` (404/5xx/timeout).
- Migration `AddProspectuses`: `prospectus_documents` (unique `(instrument_id, sha256)`, `is_current`, partial unique
  index: one current per instrument), `prospectus_sections`.
- Logs: ticker, hash prefix, counts, error codes. Never section text or PDF bytes.

### 5. Api (`Endpoints/ProspectusEndpoints.cs`)
| Method and route | Policy | Result |
| --- | --- | --- |
| `POST /api/v1/admin/instruments/{ticker}/prospectus/fetch` | `CatalogAdmin`, rate `uploads` | 201 `Created` / 200 `Unchanged` with the ingestion result; 404; 422 for the `Prospectus.*` fetch and PDF errors; 502 is not used |
| `POST /api/v1/admin/instruments/{ticker}/prospectus` (multipart, field `file`) | `CatalogAdmin`, rate `uploads` | same results; 413 over 10 MB; antiforgery disabled on this endpoint (bearer tokens, no cookies) |
| `GET /api/v1/instruments/{ticker}/prospectus` | signed in, `reads` | current document metadata, source URL, section kinds and lengths, `attribution`; 404 `Prospectus.NotIngested` |
| `GET /api/v1/admin/instruments/{ticker}/prospectus/sections/{kind}` | `CatalogAdmin`, `reads` | section text |

### 6. Script
`scripts/ingest-prospectuses.ps1`: gets a dev token for `admin` (or takes `-Token`), calls the fetch endpoint for each
active ticker (or `-Tickers`), waits one second between calls, prints a table (ticker, status, pages, sections found,
missing, warnings). `-WhatIf` lists what it would call.

### 7. Manual check against Vanguard (owner's machine, recorded in the PR body)
With `-StartAspire -DevAuth`, run the script for `VTI`, `VBIAX` and `VMFXX` only. Report sections found and missing
per ticker. If a real layout breaks the splitter, add the variant to the heading table and a synthetic test that
reproduces it (no Vanguard text in the test).

### 8. Docs
`docs/dev-environment.md` (how to ingest locally), `README.md` (Phase 2 status), contract "VestAlign status" row 13
note (upload limit 10 MB now has an endpoint).

## Acceptance criteria
- [ ] Synthetic ETF-style and mutual-fund-style PDFs (generated in tests with PdfPig's document builder) split into the
      expected sections; a PDF without `Principal Risks` ingests with the warning.
- [ ] Same file twice → second call `Unchanged`, no new rows; a changed file → new current document, the old one kept.
- [ ] Every SSRF and file rule rejects with its code (tests below); the URL in a request body or query is ignored.
- [ ] Non-admin → 403 on admin routes; signed-out → 401; investor can read metadata but not section text.
- [ ] Manual check for the three tickers reported; build 0 warnings; tests green locally and in CI.
- [ ] `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** splitter (heading variants, order, missing kinds, text before the first heading, empty pages,
  section length limit), `ProspectusDocument` invariants and current switching.
- **Unit (Application):** ingestion flows with fakes (created, unchanged, new version, instrument not found, fetch
  error passthrough, extractor failure → `Prospectus.Unreadable`).
- **Unit (Infrastructure):** IP classification (IPv4 and IPv6 private, loopback, link-local, unique-local, mapped
  addresses); fetcher with a fake handler: wrong host, http scheme, 302 to another host, oversized stream (cut at
  10 MB without reading all), wrong content type, missing magic bytes, 404, timeout.
- **Integration (HTTP, Testcontainers):** upload flows (created, unchanged, new version, 413, not a PDF), fetch flow
  with the fetcher replaced by a fake returning a synthetic PDF, authorization matrix, partial unique index (one
  current per instrument), no section text in captured logs.
- **Architecture:** PdfPig and `System.Net.Http` types only in Infrastructure.

## Rules to respect
`AGENTS.md`, `.claude/rules/*`, ADR-0007, ADR-0009. English everywhere. Amend ADR-0007 in this PR if a decision
above changes what it says (for example "documents are stored with SHA-256…" stays true; "the PDF is not stored" is
a refinement: add an amendment line).

## Out of scope
Citations and public excerpts (#15), chunking and embeddings (#17), catalog UI and admin screens (#13), scheduled
re-ingestion, OCR for scanned PDFs.

## Commit plan (no push)
1. `docs: add Brief #12` (if not on `main`)
2. `feat: add the prospectus document model and the section splitter`
3. `feat: add prospectus ingestion use cases`
4. `feat: add PDF extraction, the guarded fetcher and persistence`
5. `feat: add prospectus admin and read endpoints`
6. `chore: add the prospectus ingestion script`
7. `docs: update docs, contract status and ADR-0007 amendment`
8. `docs: add Brief #12 decisions delta` (last; include the planning decisions above)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template; test counts, the manual check table, the SSRF test list.
Title exactly as in the header.

## Report back
Plan versus result, deviations, the extractor choice, the manual check results, Close-out block with the owner's
commands (push, `gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only;
git branch -D feat/prospectus-ingestion`), and the Decisions delta already committed.
