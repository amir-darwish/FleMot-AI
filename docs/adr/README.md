# Architecture Decision Records

An ADR records one decision: the problem, the choice, the alternatives we rejected and the consequences.
To add one, copy `0000-template.md` to the next number, fill it in, and add a line below in the same PR.

| ADR | Title | Status | Date |
|---|---|---|---|
| [0001](0001-architecture.md) | One project with feature folders and repositories | Accepted | 2026-11-28 |
| [0002](0002-database-and-hosting.md) | PostgreSQL with EF Core on a small VPS with Docker Compose | Accepted | 2026-11-29 |
| [0003](0003-error-handling.md) | Domain exceptions, one global handler, ProblemDetails for every error | Accepted | 2026-11-29 |
| [0004](0004-users-and-languages.md) | Users keyed by our own id, minimal data, two language concepts from config | Accepted | 2026-12-06 |
| [0005](0005-gemini-client-and-word-cache.md) | Gemini at search time, behind a shared word cache | Accepted | 2026-12-17 |
| [0006](0006-angular-web-app.md) | Angular web app, rendered in the browser, with signals and plain CSS | Accepted | 2026-12-25 |
