---
paths:
  - "src/backend/**/*.cs"
---

# Backend rules (Clean Architecture)

- Use cases live in `VestAlign.Application/Features/<Area>/<UseCase>/`: the command or query record, its handler,
  its `IValidator<T>` and the response DTO. Handlers return `Result<T>`.
- Endpoints (`VestAlign.Api/Endpoints/<Area>Endpoints.cs`) map under the `/api/v1` group, bind the request, call
  `ISender.Send`, and map the result with `ToHttpResult()`. No logic, no repositories, no DbContext.
- Every endpoint declares `WithName`, `WithSummary`, `Produces<T>` and a `ProducesProblem` per expected 4xx; the group
  adds `WithTags`, 401 and 403. Anonymous: only `/health`, `/alive`, `GET /api/v1/meta` and
  `GET /api/v1/methodology` (policy `anonymous`), `/dev/token` (Development) and API docs.
- Errors map to RFC 9457 ProblemDetails with a stable `code` extension. Never leak stack traces, SQL or input values.
- Repositories and read services take the owner from `ICurrentUser`; a query on user data without `owner_id` is a bug.
- Read services project with `AsNoTracking()` to DTOs; paging via `PagedRequest`/`PagedResponse<T>`, sort fields from
  a whitelist.
- Mutable aggregates use `xmin` as the concurrency token; updates require `If-Match` (`412` stale, `428` missing).
- Time from `TimeProvider`; ids are strongly typed records; money is never modelled (no amounts are collected).
- Logs: message templates with ids and outcome codes only. Never answers, scores tied to a user, tokens or file text.
