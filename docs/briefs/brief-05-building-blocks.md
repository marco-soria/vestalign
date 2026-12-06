# Brief #5 — Building blocks: Result, mediator, ProblemDetails, startup migrations, rate limiting, forwarded headers

How to run it (Windows, PowerShell 7, from `D:\dev\projects\vestalign`; Docker Desktop running):
1. `git switch main; git pull --ff-only`. This file is in `docs/briefs/` (committed on the branch).
2. `claude` → `Read docs/briefs/brief-05-building-blocks.md and execute it. Present your plan first and wait for my approval.`

| Item | Value |
| --- | --- |
| Branch | `feat/building-blocks` |
| PR title (exact, becomes the squash commit) | `feat: add result types, mediator, error handling, startup migrations and request protection` |
| Phase | 0 Foundations |

---

## Goal
Everything a use case needs before the first business slice: `Result`/`Error`, the custom mediator with its pipeline
behaviors, the mapping from `Result` to HTTP and RFC 9457 ProblemDetails, EF Core migrations applied at startup under
a PostgreSQL advisory lock, rate limiting on by default and forwarded headers secure by default. One anonymous
endpoint (`GET /api/v1/meta`) proves the path end to end. Contract rows 5, 7 (API side) and 13.

## Context
- Binding: `AGENTS.md`, `.claude/rules/backend.md`, `.claude/rules/testing.md`, ADR-0001, ADR-0003, ADR-0004,
  `docs/decisions.md` (newest first), contract rows 5, 7, 13.
- Reference (copy and adapt, never reference), in `$env:TEMP\finguard-ref` (refresh with `git pull --ff-only`):
  `src/backend/BuildingBlocks/Results/` (Result, Error), `src/backend/FinGuard.Api/Errors/GlobalExceptionHandler.cs`,
  `Persistence/ModuleMigrations.cs` (advisory lock), `RateLimiting/RateLimitingSetup.cs` and
  `ForwardedHeadersSetup.cs` (FinGuard D-459, D-323), and their tests. FinGuard uses Wolverine; VestAlign replaces it
  with its own mediator (ADR-0003), so take only the parts that are not Wolverine-specific.
- VestAlign has one DbContext and no tenants: one migration set, no tenant partition in the rate limiter (a per-user
  partition arrives with authentication in Brief #6).

## Environment rules
Never push; versions only from CPM (add with the script, comment the line); `-Snapshot` first, `-Stop` last.

## Preflight
```powershell
pwsh scripts/dev-session.ps1 -Snapshot
git -C "$env:TEMP\finguard-ref" pull --ff-only
dotnet --version; docker version --format '{{.Server.Version}}'
dotnet tool restore; dotnet tool run dotnet-ef --version
```

## Tasks

### 1. Branch
`git switch -c feat/building-blocks`; commit this brief (`docs: add Brief #5`) unless it is already on `main`.

### 2. Domain: `Result` and `Error` (`VestAlign.Domain/Common/`)
- `Error(string Code, string Message, ErrorType Type)` with `ErrorType` `Validation`, `NotFound`, `Conflict`,
  `Unauthorized`, `Forbidden`, `PreconditionFailed`, `PreconditionRequired`. Codes are stable strings
  (`Area.Reason`, e.g. `Assessment.NotFound`); messages are fixed text, never input values.
- `Result` and `Result<T>` (success/failure, `Errors` list for validation), implicit conversions where FinGuard has them.
- `ValidationError` carrying several field errors (`field`, `code`, `message`).

### 3. Application: mediator (`VestAlign.Application/Abstractions/Messaging/`)
- `ICommand<TResponse>`, `IQuery<TResponse>`, `ICommandHandler<TCommand,TResponse>`, `IQueryHandler<TQuery,TResponse>`,
  `IPipelineBehavior<TRequest,TResponse>`, `ISender` with `Send`. `TResponse` is always a `Result`/`Result<T>`.
- `IValidator<TRequest>` returning a list of field errors; no external validation library (VA-D-003).
- Behaviors, outermost first: `LoggingBehavior` (request type name, duration, outcome `Success`/error code; never the
  payload), `ValidationBehavior` (all validators; failures short-circuit with a `Validation` result),
  `UnitOfWorkBehavior` (commands only: one `IUnitOfWork.SaveChangesAsync` after a successful handler; never for
  queries).
- `AddApplication(this IServiceCollection)` registers handlers, validators and behaviors by scanning the Application
  assembly (no runtime code generation). It references only `Microsoft.Extensions.DependencyInjection.Abstractions`
  and `Microsoft.Extensions.Logging.Abstractions` (add them to CPM on the 10.x line).
- Ports: `IUnitOfWork`, `ICurrentUser` (interface only; the implementation comes in #6).

### 4. Infrastructure: persistence
- `VestAlignDbContext` implements `IUnitOfWork`. First migration `Initial` (history table
  `vestalign.__ef_migrations_history`, no business tables yet), design-time factory, `Migrations/` excluded from
  analyzers as FinGuard.
- `DatabaseMigrator` (hosted startup step before the app serves requests): opens a connection, takes
  `pg_advisory_lock(<VestAlign key>)`, runs `Database.MigrateAsync`, releases the lock in `finally`. The key is a
  documented 64-bit constant derived from "vestalign" (never FinGuard's value). Idempotent; a second instance waits
  and then finds nothing to do (contract row 5).
- `DomainEvents`: aggregate base class with a domain-event list and an in-process dispatcher invoked after a
  successful `SaveChanges` (ADR-0003). No events exist yet; keep it minimal and tested.

### 5. Api: HTTP mapping and errors
- `ResultExtensions.ToHttpResult()`: success → 200/201/204 as asked by the endpoint; `Validation` → 400 with
  `errors` (field → codes); `NotFound` → 404; `Conflict` → 409; `Unauthorized` → 401; `Forbidden` → 403;
  `PreconditionFailed` → 412; `PreconditionRequired` → 428. Every 4xx is ProblemDetails with `code` and `traceId`
  extensions.
- `GlobalExceptionHandler : IExceptionHandler` → 500 ProblemDetails, fixed title, `traceId`, no exception text, stack
  trace, SQL or input value. Logs the exception once with the trace id.
- `AddProblemDetails()`; status-code pages for 404/405 also return ProblemDetails.

### 6. Api: request protection
- **Forwarded headers** (contract row 7, API side; FinGuard D-459): `ForwardedHeaders:KnownNetworks` (CIDR list) from
  configuration; empty = loopback only, restored even if `ASPNETCORE_FORWARDEDHEADERS_ENABLED` clears the lists; an
  invalid CIDR fails the start; `ForwardLimit = 1`; `X-Forwarded-For` and `X-Forwarded-Proto`. Middleware first in
  the pipeline. No "trust all" switch (VestAlign has no Azure path).
- **Rate limiting** (contract row 13): global limiter partitioned by client IP (after forwarded headers) for
  anonymous calls and named policies ready for later slices: `reads` (120/min), `anonymous` (20/min), `uploads`
  (10/min), `assessments` (10/min). Values from `RateLimiting:*PerMinute`; Development raises them as FinGuard D-323.
  Rejection → 429 ProblemDetails (`code` `RateLimit.Exceeded`) with `Retry-After`. `/health` and `/alive` are exempt.
  The partition key never appears in logs.

### 7. First endpoint: `GET /api/v1/meta`
- Query `GetMetaQuery` → handler returns `Result<MetaResponse>`: `apiVersion` ("v1"), `buildVersion`
  (informational assembly version), `disclaimer` (exact text from baseline section 1), `suitabilityPolicyVersion`
  (null until Phase 1). `AllowAnonymous`, policy `anonymous`, `WithName`/`WithSummary`/`Produces`/`ProducesProblem`
  per `.claude/rules/backend.md`.
- Add it to the allowed anonymous list in `.claude/rules/backend.md`.

### 8. Architecture rules (extend `VestAlign.ArchitectureTests`)
5. Endpoint classes (`VestAlign.Api.Endpoints*`) do not depend on `VestAlignDbContext`, `IUnitOfWork` or any
   `*Repository`/`*ReadService` type; they depend on `ISender`.
6. Every `ICommandHandler<,>`/`IQueryHandler<,>` implementation returns a `Result` type and lives in
   `VestAlign.Application.Features.*`.
7. `Result`, `Error` and the mediator abstractions are not public in `Api` or `Infrastructure` (they live in
   Domain/Application only).
Prove each new rule with a temporary violation, as in Brief #4.

### 9. Docs
- `docs/dev-environment.md`: "Refreshing pinned image digests" (`docker buildx imagetools inspect`, update
  `src/backend/Shared/PostgresImage.cs`, run the AppHost and integration tests). Follow-up from Brief #4.
- `AGENTS.md`: the migration command (`dotnet tool run dotnet-ef migrations add <Name> --project
  src/backend/VestAlign.Infrastructure --startup-project src/backend/VestAlign.Infrastructure --output-dir
  Persistence/Migrations`) and the error-code convention.
- Contract "VestAlign status": rows 5 and 13 → `Met (local)`; row 7 → `Partly` (API side; entry container in #7).

## Acceptance criteria
- [ ] Build 0 warnings; format clean; all tests green locally and in CI.
- [ ] `-StartAspire`: the api applies `Initial` on an empty database; restarting applies nothing; the migrations
      history table is in schema `vestalign`.
- [ ] `GET /api/v1/meta` → 200 with the exact disclaimer; 21 anonymous calls in a minute → the 21st is 429 with
      `Retry-After` (production defaults in the test host).
- [ ] An unknown route → 404 ProblemDetails; a thrown exception → 500 ProblemDetails without exception text.
- [ ] Architecture rules 5–7 shown failing with a temporary violation, then green.
- [ ] `-Stop` → "Still running: none".

## Tests
- **Unit (Domain):** `Result` success/failure invariants; `Error` equality; `ValidationError` aggregation.
- **Unit (Application):** mediator dispatches to the right handler; behavior order (logging → validation → unit of
  work); validation failure short-circuits and never calls the handler nor `SaveChanges`; unit of work runs for
  commands only and not after a failed result; logging writes no payload (`FakeLogger` from
  `Microsoft.Extensions.Diagnostics.Testing`, add to CPM); `GetMetaQuery` handler returns the baseline text.
- **Integration (HTTP, Testcontainers):** migrations on startup; two factories started in parallel against the same
  database both start and the history has one row per migration (advisory lock); `/api/v1/meta` 200 and its OpenAPI
  entry; 429 with `Retry-After`; `X-Forwarded-For` ignored from an untrusted peer and honored from a configured
  network (FinGuard's tests); invalid `KnownNetworks` fails startup; test-only endpoints, mapped only by the test
  factory, prove each `ErrorType` → status code and the 500 handler.
- **Architecture:** rules 5–7.

## Rules to respect
`AGENTS.md`, `.claude/rules/backend.md`, `.claude/rules/testing.md`, ADR-0001, ADR-0003, ADR-0004. English everywhere.

## Out of scope
Authentication, `ICurrentUser` implementation, user partition in the limiter, `/api/v1/me` (#6); Compose, nginx,
`TRUSTED_PROXY_CIDR` (#7); any business entity (Phase 1); HybridCache wiring (first used in Phase 2).

## Commit plan (no push)
1. `docs: add Brief #5` (if not on `main`)
2. `feat: add result and error types`
3. `feat: add the mediator with logging, validation and unit-of-work behaviors`
4. `feat: apply migrations at startup under an advisory lock`
5. `feat: map results and exceptions to problem details`
6. `feat: add forwarded headers and rate limiting`
7. `feat: add the meta endpoint`
8. `test: add architecture rules for endpoints and handlers`
9. `docs: update dev environment, commands and contract status`
10. `docs: add Brief #5 decisions delta` (last; the PR must carry it)

## Pull request
Body in `.git/vestalign-pr-body.md` following the template, with test counts and the rule-failure messages. Title
exactly as in the header.

## Report back
Plan versus result, deviations, packages added, test counts, Close-out block with the owner's commands (push,
`gh pr create` with the exact title and body file, then `git switch main; git pull --ff-only; git branch -D
feat/building-blocks`), and the Decisions delta already committed.
