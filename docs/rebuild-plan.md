# FleMot backend rebuild – plan

## Context
The current backend (`backend/FleMot.Api`) works, but it feels like spaghetti:
- Business rules leak into the wrong places. Search creates users, controllers catch exceptions themselves, and `GeminiService` decides what an "invalid word" is.
- "French" is hard-coded in 6 places.
- Saving a word is not atomic, and there are no DB indexes.
- There is no global error handling. Swagger is exposed in Production. Logging uses `Console.WriteLine`.

Issue #9 was paused on 2026-11-28 so the backend can be rebuilt feature by feature instead of patched. The rebuilt backend will serve **several clients** (React Native mobile and an Angular web app). It must be ready for future features: more languages, quizzes, audio (TTS) and premium, and it must keep AI costs under control as users grow.

Goal: a simple, consistent backend with written rules (ADRs), built by me (junior developer), reviewed by Claude.

## Decisions agreed
- **Strategy:** New code goes in under `/api/v1`, one feature at a time.
  Nobody used the old API, so the old code and MongoDB are deleted before Sprint 5, in one PR. The tag `legacy-mongo-api` keeps the old code.
  The old React Native app stopped working then. It was deleted on 2026-12-25 (tag `legacy-react-native-app`).
- **API contract:** free to break. The API is a product contract for mobile and web, and must contain no client-specific logic.
- **Endpoints:** Controllers, not Minimal APIs.
- **Hosting:** a small VPS (a few euros per month) with Docker Compose. It runs the API, PostgreSQL and Caddy (reverse proxy with automatic HTTPS).
- **Database:** PostgreSQL + EF Core.
  - The current MongoDB holds only local test data, so nothing is migrated.
  - MongoDB is removed completely before Sprint 5, together with the old code.
- **Structure:** one project with feature folders and repositories.
  - Folders: `Features/{Users,Search,Words}` (controller, service, repository interface, rules, entity, DTOs), `Infrastructure/{Db,Gemini}` (`AppDbContext`, EF configurations, migrations, repository implementations, Gemini client), `Shared/{Errors,Auth}`.
  - Rules to write into ADR 0001:
    1. Only repositories touch `AppDbContext`. Only `Infrastructure/` talks to Gemini or TTS.
    2. Repositories never call `SaveChangesAsync`. The service commits once, through a small `IUnitOfWork` that `AppDbContext` implements.
    3. Repositories are specific, not a generic `IRepository<T>`. Methods are named for their use.
    4. Repositories return entities or lists, never `IQueryable`.
    5. Business rules are pure functions (e.g. `SearchWordRules.IsAllowed`) and are unit-tested without a database.
- **Scope:** existing features only.
  - Users, search (with the shared cache) and saved words, plus a multi-language data model.
  - The rebuild is done when Sprint 7 is merged.
- **Languages:** two concepts, the learning language and the translation language, stored as BCP 47 tags (today two-letter codes, see ADR 0004).
  - At first only French is enabled (`SupportedLearningLanguages: ["fr"]`).
  - Translation languages have their own list (`SupportedTranslationLanguages`). The two languages of a user must differ.
  - English is added later through config plus prompt tests, with no migration.
- **Auth:** keep Firebase Auth with the current JwtBearer validation. Token failures are logged through `ILogger`, without the full exception.
  - The `users` primary key is our own `Guid`. `firebase_uid` is a separate `UNIQUE` column.
  - Store the minimum: id, firebase_uid, plan, learning and translation languages, created_at. No name or email.
  - `User → SavedWords` uses cascade delete.
- **Plan / premium:** `enum Plan { Standard, Premium }`, stored as text.
  - A user becomes premium only by a manual SQL update.
  - The limits live in a `PlanLimits` config section bound with the options pattern: standard = 2 examples and 30 searches per day, premium = 4 examples and 300 searches per day (fair use).
  - Saved words have no limit: they cost no Gemini call, and a long list is the point of the app.
- **Cost control:**
  - A shared word cache: one Gemini call per word, shared by all users.
  - Graduated abuse protection: no automatic bans.
  - TTS runs on the device first.
- **Testing:**
  - Unit tests cover the pure rules (rules, normalization, pre-filter, example count) and the Gemini client (with a mocked `HttpMessageHandler`).
  - Integration tests cover every endpoint: `WebApplicationFactory` with a real Postgres from Testcontainers and a fake Gemini.
  - Few or no mock-based service tests.
  - One container per test run. The DB is reset between tests: `TRUNCATE` while there is one table.
    Sprint 6 decides whether Respawn is needed, when more tables exist.
  - No coverage target. Each issue tests its success path and every error code listed in `api-v1.md`.
  - Unit tests carry `[Trait("Category","Unit")]`.
- **CI:** GitHub Actions runs build + all tests on every PR, starting in the Skeleton sprint. `main` has branch protection and requires a green CI.
- **Observability:**
  - `ILogger` with message templates and the built-in JSON console formatter.
  - Docker logs capped with `max-size` and `max-file`.
  - Every ProblemDetails carries a `traceId`.
  - An external uptime monitor checks `/health`.
  - A Google budget alert and a quota cap are set on the Gemini key.
  - Gemini tokens and cache hits and misses are logged.
- **Backups (start simple, grow with real users):**
  - a nightly `pg_dump` with 7 days kept
  - the VPS provider's automatic server backups turned on
  - one restore tested and documented in `docs/runbook.md`
  - encrypted copies at a second provider only before the public launch (ADR 0002)

## ADRs (I write them, Claude reviews)
| ADR | Content | Needed before |
|---|---|---|
| 0001 Architecture | One project, feature folders, repositories + unit of work, the 5 rules. Rejected: Core + Api, 4-project Clean Architecture, `DbContext` directly in services | Sprint 3 |
| 0002 Database & hosting | VPS + Compose + Caddy + PostgreSQL/EF Core, backups. Rejected: SQLite, staying on MongoDB, PaaS | Sprint 3 |
| 0003 Error handling | Domain exceptions → one global handler → ProblemDetails with a `traceId` (same format for every client) | Sprint 3 |
| 0004 Users & languages | Own Guid + firebase_uid, minimal data, learning vs. translation language, ISO codes, enabled-languages config | Sprint 5 |
| 0005 Gemini client & word cache | `gemini-3.8-flash` through a typed `HttpClient`, structured JSON output, key in a header (supersedes #10), timeouts, the shared word cache, automatic spelling correction. Rejected: Flash-Lite, the free tier, the Interactions API | Sprint 6A |
| Abuse protection | Rate limit, daily limit, invalid-word cache. Cooldown postponed. Rejected: Redis, automatic bans. A new ADR or an update of 0005 | Sprint 6B |

## Sprints (issues are planned only for the next sprint, 3–6 each)

**Sprint 2 – Decisions (docs only)**
1. `docs:` update `CLAUDE.md` on a branch:
   - Roadmap = rebuild + early deploy.
   - Structure and layering rules point to ADR 0001.
   - The DB is PostgreSQL.
2. ADR 0001, ADR 0002 and ADR 0003.
3. `docs:` API v1 contract in `docs/api-v1.md`:
   - endpoints and request/response JSON
   - ProblemDetails error codes, including 429
   - pagination
   - a BCP 47 language tag on each example
   - CORS origins
4. I close the issues the rebuild makes obsolete (#11, #12, #14, #15, and #10 as superseded by ADR 0005), each with a comment saying why.

**Sprint 3 – Skeleton (code)**
Only what the code uses now. Anything that waits for its first real user moves to that sprint.
1. CI: rewrite `.github/workflows/dotnet-ci.yml` as `dotnet build -warnaserror` + `dotnet test` on every PR. Then I turn on branch protection for `main`.
2. `.editorconfig` with explicit types (#16).
3. The new folders. The Firebase settings with the options pattern and `ValidateOnStart`. The JSON console formatter. Swagger in Development only.
4. `AppDbContext` + `IUnitOfWork` + the PostgreSQL connection string. The test factory starts a `Testcontainers.PostgreSql` container. No migration yet.
5. A real `/health` with a small custom check (`Database.CanConnectAsync`). The Mongo health check is removed.
6. Global exception handler + ProblemDetails with `internal_error` and a `traceId`. `UseDeveloperExceptionPage()` is removed.

Moved out of Sprint 3: the compose `db` service (Sprint 4), and the items listed under Sprints 5 and 6.

**Sprint 4 – Container baseline (local)**
There is no VPS and no domain yet. They are bought only for a complete MVP that people can test.
So nothing is deployed before the Deploy sprint. This sprint makes the production containers run locally instead.
- The Dockerfile runs as the non-root `app` user, with a `.dockerignore`. CI builds the image on every PR.
- `docker-compose.yml` runs `api` and `db`. The api port is published on `127.0.0.1` only, until the Deploy sprint adds Caddy.
- `docker-compose.dev.yml` runs the dev database (host port 5433). It also runs MongoDB until the old code is removed before Sprint 5. It replaces the hand-made `flemot-postgres` container.
- Done when `docker compose up` answers `Healthy` on `/health`, and 503 when `db` is stopped.

**Before Sprint 5 – Remove the old backend**
Nobody used the old API, so the old code goes now instead of in Sprint 8.
1. This plan is updated first, because the old code is the source of the inventory under Sprints 6 and 7.
2. The annotated tag `legacy-mongo-api` is created on `main` and pushed.
3. One PR deletes the old controllers, services, repositories, models, exceptions and their tests, `FleMot.Api.http`,
   and the MongoDB packages, config and dev container. It is a breaking change, so it has its own issue with no milestone.
- Done when `git grep -i mongo` matches only history in the docs, `docker compose up` answers `Healthy`, and the build and tests are green.

**Sprint 5 – Users**
- ADR 0004.
- Moved here from Sprint 3, because this sprint is their first real use:
  - `PlanLimits` with the options pattern.
  - The first migration (the `users` table), applied when the API starts. `dotnet-ef` and `Microsoft.EntityFrameworkCore.Design`.
    A config switch turns it off for the tests that start the API without a database.
  - A per-test DB reset with `TRUNCATE`.
  - `DomainException` with its `Code`, added with the first real domain exception.
  - `UseStatusCodePages` + `CustomizeProblemDetails` for the `unauthorized` code, and `validation_failed`.
    `rate_limited` moves to Sprint 6, its first use. `forbidden` waits for its first rule.
- The race on the first `GET /api/v1/me` moves to Sprint 6, which builds the same unique-violation handling for the word cache.
  Until then the `UNIQUE firebase_uid` constraint keeps the data correct, and a rare 500 is fixed by a retry.
- The `users` table: own Guid, `UNIQUE firebase_uid`, plan, languages, created_at.
- `GET /api/v1/me` gets or creates the user from the Firebase token. This is the only place a user is created.
- `PUT /api/v1/me/languages` takes codes validated against the supported-languages config.
  The two languages must differ (400 `same_language`). This is a pure rule with a unit test.
- Tests: the language rules (unit); 401, 200 and 400 (integration).
- After the first migration, `docker compose up` still answers `Healthy`. Testcontainers does not test the migration that runs when the container starts.

**Sprint 6 – Search, split in two**
- 6A makes search work: ADR 0005, the `/me` race, normalization and the pre-filter, the Gemini generator, the search endpoint with the cache (issues #76 to #80).
- 6B adds the limits and the protection. Search is not opened to outside users before 6B is done.
  Work order: #86 to #90. Corrections are remembered before the limit exists, so the limit is checked on the corrected word.
- First step: read the old search code at the tag, and compare it with this plan. Each gap becomes a "Done when" line.
  Files: `Services/GeminiService.cs`, `Services/WordSearchService.cs`, `Controllers/WordsController.cs`, `Models/Gemini/`,
  and the tests `GeminiServiceTests`, `WordSearchLogicTests`, `WordControllerTests`.
  Read a file with `git show legacy-mongo-api:backend/FleMot.Api/Services/GeminiService.cs`.
- Kept from the old code:
  - The structured output marks an invalid word with a field (`isValidWord`), not a text search for "error" (ADR 0005).
  - The prompt uses the language name ("English"), mapped from the ISO code.
  - The model name (`gemini-3.8-flash` with low thinking today) lives in the Gemini options, not in code.
  - A pure rule checks the generated examples: count and non-empty fields. A bad answer gives 503, not 400.
- Moved here from Sprint 5: the race on the first `GET /api/v1/me` (a unique violation becomes a re-read),
  the `rate_limited` code, and the choice between `TRUNCATE` and Respawn.
- ADR 0005 chose one cache entry per language pair, `UNIQUE(word, learning_lang, translation_lang)`.
  Shared sentences with translations added on demand were rejected for now: there is one translation language today.
  Generating every supported language in one call was rejected too: slower first answers, more broken output,
  and wasted translations when most words are wanted in one language only. The API contract is the same for every option.
- 6A, after ADR 0005:
  - The Gemini settings with the options pattern (moved here from Sprint 3).
  - `IExampleGenerator` in `Features/Search`, implemented in `Infrastructure/Gemini`.
  - The API key goes in a header. Structured JSON output. A timeout.
  - The prompt is built from the learning and translation languages, with a `prompt_version`.
  - Tokens (`usageMetadata`) are logged.
  - A spelling mistake is corrected in the same call (`correctedWord`). The response shows it in `correctedFrom`.
- **Shared word cache (6A):**
  - A `word_entries` table: id (Guid v7), normalized word (trim, lowercase, Unicode NFC, typographic apostrophe mapped to a plain one), learning language, translation language, examples (`jsonb`), `model`, `prompt_version`, created_at, with `UNIQUE(word, learning_lang, translation_lang)`.
  - The cache is read first; Gemini is called only on a miss. Hits and misses are logged.
  - Always generate 4 examples. Premium sees 4, standard sees the first 2 (counts from `PlanLimits`).
  - A concurrent first insert is handled by the unique constraint: on a conflict, re-read the entry.
- **Cache of bad input (6B):** invalid words and corrections are kept in `IMemoryCache` for 7 days, per learning language (ADR 0005).
- **Graduated abuse protection (6B, except the pre-filter in 6A):**
  1. A free pre-filter runs before Gemini: max length, letters of the learning language only. It returns 400 with no Gemini call.
  2. A short rate limit against bots (`System.Threading.RateLimiting`, `[EnableRateLimiting("search")]`) returns 429 `rate_limited`.
     A daily search limit per plan (`PlanLimits`) returns 429 `daily_search_limit_reached`. It is a business limit that leads to premium:
     it counts each distinct word searched per day, cache hits included (`docs/api-v1.md`).
  3. Postponed until premium is sold: a temporary cooldown after many invalid words in a sliding window.
     Until then, invalid words count toward the daily limit.
  4. Repeat offenders are logged. A permanent ban is a manual decision only.
- `GET /api/v1/featured-words` (moved to the Angular web app step): a public list of words from the `FeaturedWords` config, read from the cache only, for visitors who have not signed in.
  It falls back to the default translation language when the requested one has no cached word, and it is rate-limited per IP.
- Every 429 sets `Retry-After`. The rate limiter does not do it by itself (it needs `OnRejected`), and neither does the global handler.
- Errors: an invalid word gives 400 and a Gemini outage or timeout gives 503, through domain exceptions and the global handler.
- Tests:
  - normalization and the pre-filter (unit)
  - Gemini parsing and failures (unit, mocked HTTP)
  - a cache hit makes no Gemini call
  - 400, 503 and 429 (integration)

**Sprint 7 – Saved words**
- First step: read the old saved-words code at the tag, and compare it with this plan. Each gap becomes a "Done when" line.
  Files: `Services/WordSaveService.cs`, `Services/WordListService.cs`, `Controllers/PersonalWordsController.cs`,
  `DataAccess/PersonalWordRepository.cs`, and the tests `PersonalWordsControllerTests`, `WordSaveServiceTests`, `WordListServiceTests`.
- The saved-word count is a `COUNT` of `saved_words` rows. There is no counter column, so it cannot drift.
- `SavedWord` = (id, user_id, `word_entry_id`, saved_at), with `UNIQUE(user_id, word_entry_id)` and a cascade from `User`. The examples are not copied.
- Save: one commit through `IUnitOfWork`. The unique constraint stops a duplicate, even between two parallel requests.
- List with pagination. Delete gives 404 if the word is unknown or belongs to another user, so the API never reveals that an id exists.
- Integration tests: duplicate, isolation between users, delete.

**Sprint 8 – Cutover (done early)**
The old code is removed before Sprint 5 instead. The old React Native app was deleted later, after ADR 0006.
The deploy sprint has no number, because its date depends on the MVP. Sprint 9 is the visual identity sprint (roadmap step 3 in `CLAUDE.md`).

**Deploy sprint (before the MVP test release)**
The items moved out of Sprint 4. Their issues are planned when the VPS and the domain are bought.
- The VPS: SSH keys only, a firewall that allows only 22, 80 and 443, Docker.
- Caddy with HTTPS for flemot.com. The api port is no longer published. Ports are checked from outside, because Docker bypasses the firewall.
- `.env` with `chmod 600`. `restart: unless-stopped` and Docker log rotation on every service.
- Backups: a nightly `pg_dump` script with 7 days kept, the provider's server backups, and one restore test on real tables, written in `docs/runbook.md`.
- An external uptime monitor on `/health`.
- Each deploy runs `docker compose pull` before `docker compose up -d`. The images use major tags (`postgres:18`), so security fixes arrive only through a pull.
- Caddy sends `/api/*` to the API first. Every other path that is not a file returns the Angular `index.html`, so a direct link to a page works.
- `index.html` and the language files are not cached for long, because their names never change. Files with a hash in their name can be cached for a year.
- The Google budget alert and quota cap on the Gemini key. If Gemini is called from anywhere public before this sprint, they come first.

## After the rebuild
- **Before the public launch (roadmap step 4), the GDPR work:**
  - `DELETE /api/v1/me` deletes the user's data, with cascade, and the Firebase account.
  - `GET /api/v1/me/export` returns the user's data as JSON.
  - A privacy policy.
  - Backups move to encrypted copies at a second provider, with an upload key that cannot delete (ADR 0002).
- **TTS:**
  - First on the device (browser `speechSynthesis`, the phone's TTS engine), at no server cost.
  - Later, server-side TTS as a premium feature: `ISpeechGenerator`, generated on first play, files cached by hash on a VPS volume served by Caddy.
- **Quizzes** (`Features/Quizzes`): the natural place for real RAG with pgvector, e.g. "a story using my saved words".
- **Also:** English as a learning language, real premium with payments (a webhook sets `Plan`), then the Angular web app.

## Working rules during the rebuild
- One issue at a time, one branch per issue (`feat/<n>-short-name`), one PR with `Closes #<n>`. Never on `main`.
- I write the code and the ADRs. Claude explains, reviews, and scaffolds only when asked, with `TODO(human)` markers.
- Explicit types instead of `var`.

## Verification (every issue)
- `dotnet build` with zero warnings (nullable warnings count as bugs).
- `dotnet test` green locally (Docker running) and in CI.
- The endpoint is checked by hand through Swagger (Development) and matches `docs/api-v1.md`.
- `dotnet list package --vulnerable --include-transitive` is clean.
- From the deploy sprint on: the feature also works on the VPS over HTTPS.
