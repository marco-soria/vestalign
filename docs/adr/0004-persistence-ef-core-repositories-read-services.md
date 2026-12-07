# ADR-0004: Persistence: EF Core with repositories and read services

- Status: Accepted, amended
- Date: 2026-12-05

## Context
FinGuard writes with EF Core and reads with Dapper (FinGuard ADR-0007). VestAlign should keep `Application` free of
persistence technology and show a different read strategy.

## Decision
- PostgreSQL 18, one database `vestalign`, one schema `vestalign`, one `VestAlignDbContext` in `Infrastructure`,
  snake_case naming, migrations applied at startup under a PostgreSQL advisory lock (contract row 5).
- Writes: one repository per aggregate root (`IAssessmentRepository`, `IInstrumentRepository`,
  `IRecommendationRepository`), interfaces in `Application`, implementations in `Infrastructure`. `IUnitOfWork`
  wraps `SaveChanges`. No generic repository.
- Reads: read-service ports per area (`IAssessmentReadService`, `ICatalogReadService`) implemented with EF Core
  `AsNoTracking()` projections to DTOs; offset pagination with `PagedRequest` / `PagedResponse<T>` and a whitelist of
  sort fields.
- Ownership: every user-owned row has `owner_id`; read services and repositories always filter by the current user
  from `ICurrentUser`, never from the request. A global query filter is not used, so the filter stays visible in
  each query and is covered by an isolation test.
- Optimistic concurrency with PostgreSQL `xmin` on mutable aggregates (instruments); the API exposes it as `ETag` and
  requires `If-Match` on updates (`412` when stale, `428` when missing).
- Local and test images: `pgvector/pgvector:pg18-*` pinned by digest; the `vector` extension is created only by the
  optional semantic-search phase.
- HybridCache (in memory) for the active catalog and policies; invalidated on catalog changes.

## Consequences
- `Application` stays testable with fakes; architecture tests forbid EF Core references outside `Infrastructure`.
- More interfaces than the pragmatic `IApplicationDbContext` approach.

## Alternatives considered
- `IApplicationDbContext` exposing `DbSet`s to `Application`: simpler, but leaks EF Core into use cases.
- Dapper for reads: already shown in FinGuard.
- Global query filters for ownership: hides the rule; FinGuard already shows them.

## Amendments
- 2026-12-06 — VA-D-112, VA-D-158, VA-D-160: suitability and catalog policies live in code as versioned objects, not
  in the database; HybridCache holds only the active catalog (Briefs #8 and #11).
- 2026-12-06 — VA-D-025, VA-D-031: the `vector` extension is created by a migration in Phase 3b and is part of the
  final scope, not optional; see ADR-0009.
- 2026-12-07 — VA-D-086, VA-D-234: rows created once per key (the user on first sign-in, the recommendation of an
  assessment) are written by one idempotent `INSERT … ON CONFLICT DO NOTHING` outside the unit of work; a lost race
  reads the winning row (Briefs #6 and #14).
