# 0003. Domain exceptions, one global handler, ProblemDetails for every error

- Status: Accepted
- Date: 2026-11-29

## Context
Today every action in `PersonalWordsController` catches exceptions itself. The same `catch` blocks are copied into each action.
The error body is not consistent. Sometimes it is `{ "message": ... }`, sometimes a plain string in French.
A client cannot parse these errors reliably.

Some errors use the wrong kind of exception. `GeminiService` throws `ArgumentException` for an invalid word,
and before #9 a Gemini outage looked like an invalid word (`docs/gotchas.md`, entry 1).
Some messages also hard-code business values: `SaveLimitExceededException` says "Limit of 10 words reached",
but the limit will come from the `PlanLimits` config.

Not every error comes from our code. The auth middleware returns 401 and 403 with an empty body.
Model validation returns 400 before the controller runs. The rate limiter will return 429.
None of these pass through a `catch` block.

The backend will serve several clients (the React Native app and an Angular web app) and several languages.
So the backend must not decide the text a user reads, and every error must have the same shape.

## Decision
Services signal a business failure by throwing a domain exception. Controllers never catch exceptions.

Domain exceptions live in `Shared/Errors`. They all inherit from one abstract `DomainException`.
Each one has a stable `Code`, written in snake_case (for example `duplicate_word`), and a short English message for developers.
Domain exceptions know nothing about HTTP. They carry no status code.

One global handler, an `IExceptionHandler` in `Shared/Errors`, turns every exception into a ProblemDetails response (RFC 9457).
It holds the only map from exception type to status code. For example:
- an invalid word gives 400
- a word that does not exist gives 404
- a duplicate word gives 409
- a reached daily search limit gives 429
- Gemini down or too slow gives 503
- any other exception gives 500

Every error response is a ProblemDetails with the same fields:
- `status` and `title`, the standard fields.
- `code`, an extension with the stable error code. Clients read this field and translate it into the user's language.
- `traceId`, an extension that links the response to the server logs.
- `detail` is optional. It is a short English text for developers. Clients never parse it or show it to users.

Errors that do not come from an exception use the same shape.
`AddProblemDetails()` with `UseStatusCodePages()` gives 401, 403 and 429 a ProblemDetails body with a `traceId`.
These two do not know our `code` field. One `CustomizeProblemDetails` callback, set in the `AddProblemDetails` options,
adds `code` from the status when no exception set it: `unauthorized`, `forbidden` and `rate_limited`.
Model validation errors use `ValidationProblemDetails`, with the code `validation_failed` and the standard `errors` field.

`Infrastructure/` translates the technical exceptions it understands into domain exceptions.
For example, a Gemini timeout or an HTTP error becomes the "service unavailable" domain exception.
No code catches an exception only to return an empty result.

A `UNIQUE` constraint violation from PostgreSQL is a technical exception too. ADR 0001 relies on these constraints
when two requests race, so the violation must not become a 500.
`Infrastructure/Db` translates it in the `IUnitOfWork` commit into a domain exception, chosen by the constraint name.
For example, a violation of the unique saved-word constraint becomes the "duplicate word" exception (409).
Where a conflict is a normal case, such as two first inserts into the shared word cache, the code re-reads the entry instead of returning an error.
The Search and Words sprints decide the exact constraint names and exceptions.

A 500 response contains only the generic title, the `code` `internal_error` and the `traceId`.
The full exception is logged on the server with `ILogger`, under the same `traceId`.
Domain exceptions (4xx) are logged without a stack trace, because they are expected.

A ProblemDetails never contains secrets, API keys, JWTs, connection strings, stack traces, exception messages from libraries,
or full auth exceptions. Logs never contain secrets, tokens or full auth exceptions either (`docs/gotchas.md`, entry 3).
Messages never hard-code business values such as the daily search limit, and never assume the learning language.

## Alternatives rejected
- **A try/catch in every controller**: this is the current code. The same blocks are copied into each action,
  and each action can return a different shape. One forgotten `catch` turns a business error into a 500.
- **The status code inside each exception** (`throw new DomainException(409)`): it saves the map in the handler.
  But services would then decide HTTP details, which ADR 0001 keeps in the HTTP layer only.
- **A `Result<T>` type instead of exceptions**: errors become visible in method signatures. But every call must check and pass on the result,
  which adds code to every service and controller. With one global handler, exceptions give the same result with less code.
  The rules that need careful testing are pure functions anyway (ADR 0001, rule 5).
- **Our own error JSON format**: it would be simple to define. But ProblemDetails is a standard.
  ASP.NET Core already produces it for validation errors, and HTTP clients and tools in Angular and React Native understand it.
- **Translated messages from the backend**: the backend would need the user's language on every error.
  A stable `code` keeps translation in the clients, where the rest of the UI text already lives.

## Consequences
What gets better:
- Every error has one shape, so each client writes its error handling once.
- Controllers become shorter: they contain no `catch` blocks.
- A user can give the `traceId` from an error, and the matching log line is easy to find.
- Error codes stay stable when the English text changes, and new languages need no backend change.

What it costs:
- Each new domain exception needs a new line in the handler's map, and a test that checks its status code.
- The list of error codes is a contract with the clients. It is written in `docs/api-v1.md`, and a code is never renamed once published.
- The map from type to status lives far from the place that throws. A reader must open the handler to see the status code.

Risks we accept:
- If someone forgets to add a new exception or a new constraint name to a map, it becomes a 500. The integration tests for every error code in `docs/api-v1.md` catch this.
- Exceptions cost more than return values. At the expected traffic this does not matter.
