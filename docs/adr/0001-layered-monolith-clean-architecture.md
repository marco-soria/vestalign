# ADR-0001: Layered monolith with Clean Architecture

- Status: Accepted
- Date: 2026-12-05

## Context
VestAlign is a portfolio project next to FinGuard, which is a modular monolith with vertical slices and Wolverine
(FinGuard ADR-0001). VestAlign should show a different, widely used architecture while staying small: one bounded
context (suitability) with a rich rule set, a catalog and a recommendation step.

## Decision
One deployable API organized in four layers with dependencies pointing inward:
- `VestAlign.Domain`: entities, aggregates, strongly typed ids, value objects (`RiskScore`, `RiskLevel`,
  `ExpenseRatio`, `EquityShare`, `HorizonBand`), domain services (scorer, eligibility, ranking), domain events,
  `Result`/`Error`. No project or package references beyond the BCL.
- `VestAlign.Application`: use cases organized as `Features/<Area>/<UseCase>/` (command or query, handler, validator,
  response), ports (repositories, read services, clock, narrators), mediator and pipeline behaviors. References
  `Domain` only, plus `Microsoft.Extensions.*.Abstractions`.
- `VestAlign.Infrastructure`: EF Core, migrations, repositories, read services, PDF extraction, HTTP fetch, narrator
  adapters, caching. References `Application` and `Domain`.
- `VestAlign.Api`: composition root, Minimal API endpoint groups under `/api/v1`, auth, rate limiting, ProblemDetails,
  OpenAPI + Scalar. Endpoints contain no logic: bind, send through the mediator, map the `Result`.

## Consequences
- The suitability rules are unit tested without infrastructure.
- Architecture tests (ArchUnitNET) enforce: `Domain` references nothing; `Application` does not reference
  `Infrastructure`, `Api`, EF Core or ASP.NET Core; endpoints do not reference repositories or the DbContext.
- More projects and mapping code than vertical slices in one project; accepted for the demonstration value.

## Alternatives considered
- Vertical slices in one project (FinGuard style): rejected, no contrast between the two portfolio projects.
- Modular monolith: rejected, one bounded context does not need modules.
