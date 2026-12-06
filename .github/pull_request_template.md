## Summary
<!-- One paragraph: what changed and why. One slice or one concern per PR. -->

## Brief and decisions
- Brief: <!-- docs/briefs/brief-NN-....md -->
- Decisions: <!-- VA-D-0xx ... from docs/decisions.md, or "none" -->
- ADR: <!-- docs/adr/....md, or "none" -->

## Changes
<!-- Bullets grouped by area: Backend, Frontend, Database (migrations), Tests, Docs/Rules. -->

## How it was tested
<!-- Commands run and results: backend unit/integration/architecture counts, frontend Vitest count,
     Playwright run when the frontend changed, manual check. -->

## Deviations and risks
<!-- Deviations from the brief (approved), new or changed risks (VA-R-xxx), follow-ups. "None" if none. -->

## Screenshots
<!-- UI changes only: light and dark. Delete this section otherwise. -->

## Checklist
- [ ] PR title is the exact Conventional Commits title from the brief (it becomes the squash commit)
- [ ] Tests added or updated (unit + integration through HTTP, ownership-isolation case where relevant)
- [ ] Architecture tests green; no new analyzer warnings
- [ ] No questionnaire answers, scores of a named user, tokens, file contents, prospectus text or personal data in logs
- [ ] Migrations reviewed (if any): additive, `owner_id` on user-owned tables
- [ ] ADR amended or new ADR added if a decision changed
- [ ] `docs/decisions.md` decisions delta written
