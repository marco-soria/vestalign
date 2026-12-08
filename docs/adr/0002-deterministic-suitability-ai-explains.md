# ADR-0002: Deterministic suitability engine, AI only adds context

- Status: Accepted, amended
- Date: 2026-12-05

## Context
A wrong risk profile or an unsuitable fund in a recommendation is a product failure. Models are non-deterministic and
can be steered by input text. FinGuard learned (FinGuard ADR-0015, D-293) that a small local model rewriting a
narrative stated wrong statuses while passing number checks.

## Decision
- Scoring, caps, the final profile, eligibility, ranking, reasons and citations are pure, deterministic code with
  versioned policies. Every result stores the policy versions it used and its reason codes.
- The `TemplateNarrator` writes the complete narrative, including every name, level and reason, and the disclaimer.
- An optional model may add one context paragraph. It receives only fixed facts (profile name, asset-class names),
  never questionnaire answers, free text or prospectus text. Its output passes a validator (no digits, tickers,
  fund names, profile or risk-level words, markup; one paragraph; length limits) or is discarded.
- No model in CI, tests or the Compose deployment until the joint Phase 6 AI decision.

## Consequences
- Reproducible, auditable results; tests never depend on a model.
- Small prompt-injection surface.
- The AI part is modest by design; its value is showing the guardrails.

## Alternatives considered
- Model chooses or ranks funds: rejected (accuracy, auditability, injection).
- Model rewrites the whole narrative with validation: rejected after FinGuard's evidence.
- No AI: rejected, an optional narrative is part of the portfolio goal.

## Amendments
- 2026-12-08 — VA-D-327, VA-D-328, VA-D-330: the template narrative is rendered on read from the stored assessment
  profile and recommendation snapshot, never stored as text. The recommendation stores the template version it is read
  with (`narrative_template_version`); templates are versioned in code (`NarrativeTemplates.V1`) and old versions stay.
  The disclaimer is a response field shown with the narrative, not a paragraph inside it. The narrative is the one
  server-written text in the recommendation response; everything else stays codes and numbers (Brief #19).
- 2026-12-08 — VA-D-347 to VA-D-366, ADR-0010: the optional context paragraph is precomputed offline and reviewed,
  never written at runtime. Its input is not the profile name: the key is the asset class of the primary pick (or
  none) and the model gets one fixed, factual description of that kind of fund, so it cannot tie a profile to holdings.
  The validator also rejects profile words by stem, `investor(s)` and further advice words (`suitable`,
  `appropriate`, `ideal`, `aligns`, `attractive`, `prefer`, …). The author may edit a paragraph during review; the
  label says so (Brief #20).
