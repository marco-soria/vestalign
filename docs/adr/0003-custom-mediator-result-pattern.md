# ADR-0003: Custom mediator, CQRS and the Result pattern

- Status: Accepted, amended
- Date: 2026-12-05

## Context
FinGuard uses Wolverine for handlers and messaging. VestAlign has no integration events between modules and no need
for a broker or outbox. MediatR changed to a commercial license; a small mediator is easy to own and test.

## Decision
- `Application/Abstractions/Messaging`: `ICommand<TResponse>`, `IQuery<TResponse>`, `ICommandHandler<,>`,
  `IQueryHandler<,>`, `IPipelineBehavior<,>`, `ISender`. Handlers return `Result<T>`.
- Registration by assembly scanning at startup into the default DI container; no runtime code generation.
- Behaviors, in order: logging (request name and outcome code, never payloads), validation (`IValidator<T>` returning
  `Error` lists; no external validation library), unit of work for commands (one `SaveChanges` per command).
- Domain events are raised by aggregates and dispatched in-process after a successful `SaveChanges`. Work that must
  not run inside a request (the optional model call) is stored as a `pending` row and picked up by a background
  worker.
- `Result`/`Error` live in `Domain`. Error types: `Validation`, `NotFound`, `Conflict`, `Unauthorized`,
  `Forbidden`, `PreconditionFailed`. The API maps them to ProblemDetails with stable error codes.

## Consequences
- No third-party mediator; about 200 lines of owned code with unit tests for dispatch and behavior order.
- No outbox: a crash between commit and in-process event handling can lose a derived action; acceptable because
  derived data (recommendation, narrative) can be recomputed from the stored assessment.

## Alternatives considered
- MediatR: rejected (license, dependency for a small surface).
- Wolverine: rejected, no messaging needs; already shown in FinGuard.
- Source-generated mediator libraries: rejected for now, extra dependency for little gain.

## Amendments
- 2026-12-06 — VA-D-220: handlers that need the commit outcome (concurrency → 412, new ETag) may call SaveChanges
  explicitly; the UnitOfWork behavior then has nothing to save, and domain events are dispatched once (Brief #13).
- 2026-12-07 — VA-D-224, VA-D-225: a recommendation is not derived by an `AssessmentCompleted` handler. It is created
  once on the user's request (`POST`, idempotent) and never recomputed, so the "lost derived action" consequence does
  not apply to it: the user asks again (Briefs #14 and #16).
