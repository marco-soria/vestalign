---
paths:
  - "src/backend/VestAlign.Domain/**"
  - "tests/VestAlign.Domain.UnitTests/**"
---

# Suitability domain rules

- `VestAlign.Domain` references nothing outside the BCL. No attributes from EF Core, ASP.NET Core or serializers.
- Value objects validate on creation and return `Result<T>` from a static `Create`; constructors stay private.
- Scoring, caps, eligibility and ranking are pure functions of their inputs plus a policy object; no I/O, no clock
  except a `DateOnly`/year passed in.
- Every decision produces reason codes (`Cap.*`, `Eligible.*`, `Ineligible.*`, `Ranked.*`, `Notice.*`); the UI and the
  template render them. Never build user-facing sentences in the domain.
- Policies (`SuitabilityPolicy`, `CatalogPolicy`) carry a version; results store it.
- Integer arithmetic for scores; `decimal` for expense ratios and shares; compare unrounded values.
- Every rule change updates the boundary tables and the golden personas in the same PR, and adds a decisions delta.
