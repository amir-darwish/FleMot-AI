# Architecture

This file describes the target backend. The old MongoDB code was deleted before Sprint 5 (tag `legacy-mongo-api`),
and the new code is built feature by feature. Until Sprint 7 is done, some names below do not exist yet.
See `docs/rebuild-plan.md`.

## Bird's-eye view
FleMot helps a learner collect vocabulary. A client (mobile or web) sends a word. The backend returns
example sentences with translations, generated once by Gemini and then served from a shared cache.
The learner can save words to a personal list, limited by their plan. Users sign in with Firebase;
the backend only checks the token. Data lives in PostgreSQL.

## Codemap
All paths are under `backend/FleMot.Api/`.
- `Features/Users/`: the current user (`GET /api/v1/me`), plan and languages.
- `Features/Search/`: word search, the pre-filter, the shared word cache, the `IExampleGenerator` interface.
- `Features/Words/`: the user's saved words: save, list, delete.
- `Infrastructure/Db/`: `AppDbContext`, EF configurations, migrations, repository implementations.
- `Infrastructure/Gemini/`: the Gemini client that implements `IExampleGenerator`.
- `Shared/Errors/`: domain exceptions and the global handler that turns them into ProblemDetails.
- `Shared/Auth/`: reading the current user from the Firebase token.
- `Shared/Persistence/`: `IUnitOfWork`, the one commit per request that services call.

Each feature folder holds its controller, service, repository interface, rules, entity and DTOs.

## Dependency rules
- Controller → Service → repository interface. A controller never calls a repository.
- `Infrastructure/` implements the interfaces that features define. Features never reference `Infrastructure/`.
- Only `Infrastructure/` touches `AppDbContext`: repositories, and the database health check. Features and services never do.
- Only `Infrastructure/` talks to Gemini (and later TTS).
- `Shared/` can be used by every folder and depends on no feature.

Why: ADR 0001.

## Request flow: searching a word
1. The short rate limit runs before the controller (Sprint 6B).
2. `SearchController` receives the word and reads the current user from the token.
3. `SearchService` normalizes the word and runs the pre-filter. Bad input returns 400 with no Gemini call.
4. The service looks up `word_entries` for (word, learning language, translation language). On a hit, it uses the entry.
   On a miss, it asks `WordCorrectionCache`, which remembers invalid words and corrections in memory for 7 days.
   A known invalid word returns 400. A known correction gives the entry of the corrected word, and `correctedFrom` is still set.
5. The service checks the daily search limit on the resulting word (Sprint 6B).
   A word already counted today passes. A new word over the limit gets 429, before any Gemini call.
   The limit counts cache hits too.
6. With no entry found, `IExampleGenerator` calls Gemini once.
   - A valid word: the new entry is saved under it.
   - A spelling mistake with a correction: the corrected word goes through the same normalization and pre-filter,
     the entry is saved under it, the correction is remembered, and the response sets `correctedFrom`.
   - No valid word and no correction: 400 `invalid_word`. The answer is remembered in `WordCorrectionCache`.
   - Two first searches of one word: the second insert breaks the unique constraint, and the service re-reads the entry.
7. The service cuts the examples to the count allowed by the user's plan.
8. Any domain exception goes to the global handler and becomes ProblemDetails with a `traceId`.
   A Gemini outage, a timeout or a bad answer gives 503.

Why: ADR 0005.

## Invariants
- A user row is created only by `GET /api/v1/me`.
- One `SaveChangesAsync` per request, called by the service through `IUnitOfWork`.
  A second one is allowed only after a unique-index conflict, to save what the conflict rolled back.
- A saved word references a `word_entries` row. Examples are never copied.
- Plan limits come from the `PlanLimits` config section. No limit is written as a number in code.
- No text in code or messages assumes the learning language is French.

## Cross-cutting concerns
**Errors.** Services throw domain exceptions. One global handler maps each one to a status code and ProblemDetails.
Controllers do not catch exceptions.

**Auth.** JwtBearer validates the Firebase token. The user is found by `firebase_uid`. Our own `Guid` is the key
used everywhere else.

**Config.** Settings are bound with the options pattern. Secrets come from user-secrets locally and from
environment variables on the VPS.

**Logging.** `ILogger` with message templates and JSON output. Secrets and tokens are never logged.

**Tests.** Test classes are named after the feature they test, not the route: `UsersTests` for `Features/Users`.
A test method is named after the request, the scenario and the result: `GetMe_SecondCall_ReturnsSameUser`.
