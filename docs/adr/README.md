# Architecture Decision Records

Format: Status, Date, Context, Decision, Consequences, Alternatives. One decision per file. Never edit an accepted
ADR to change its meaning: add a new one that supersedes it. A later decision that refines an ADR is recorded
as a dated entry in its `## Amendments` section and its status becomes "Accepted, amended". FinGuard's ADRs are cited as "FinGuard ADR-00xx".

| ADR | Title | Status |
| --- | --- | --- |
| [0001](0001-layered-monolith-clean-architecture.md) | Layered monolith with Clean Architecture | Accepted |
| [0002](0002-deterministic-suitability-ai-explains.md) | Deterministic suitability engine, AI only adds context | Accepted, amended |
| [0003](0003-custom-mediator-result-pattern.md) | Custom mediator, CQRS and the Result pattern | Accepted, amended |
| [0004](0004-persistence-ef-core-repositories-read-services.md) | Persistence: EF Core with repositories and read services | Accepted, amended |
| [0005](0005-local-first-joint-vps-deployment.md) | Local first, joint VPS deployment with FinGuard | Accepted, amended |
| [0006](0006-identity-entra-external-id-user-owned-data.md) | Identity: Entra External ID, user-owned data, admin role | Accepted, amended |
| [0007](0007-instrument-universe-and-citations.md) | Instrument universe, prospectus ingestion and section citations | Accepted, amended |
| [0008](0008-compose-deployment-shape.md) | Compose deployment shape | Accepted |
| [0009](0009-semantic-exploration-pgvector-offline-embeddings.md) | Semantic exploration with pgvector and offline embeddings | Accepted, amended |
| [0010](0010-precomputed-context-paragraph.md) | Precomputed context paragraph | Accepted |
