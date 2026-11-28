# 0001. One project with feature folders and repositories

- Status: Proposed
- Date: 2026-11-28

## Context
The current backend works, but business rules sit in the wrong places.
`WordSearchService` creates users, and it picks the example count by comparing the role to `"premium"`.
`GeminiService` decides that a word is invalid by looking for `"error"` in the response text.
`PersonalWordsController` catches domain exceptions itself.
These problems come from where code lives, not from MongoDB. They would come back with any database.

The backend is being rebuilt feature by feature (`docs/rebuild-plan.md`).
It will serve several clients: the React Native app and an Angular web app.
So every rule must live in the backend, in one place, and never in a client.
Planned features (more languages, quizzes, audio, premium) will add more rules.
Those rules must be easy to find and easy to test.

One junior developer builds and maintains the backend.
The structure must be simple enough to keep consistent alone, and strict enough that a code review can check it.

## Decision
The backend stays one ASP.NET Core project. Code is grouped by feature first.

- `Features/{Users,Search,Words}`: each folder holds its controller, service, repository interface, rules, entity and DTOs.
- `Infrastructure/{Db,Gemini}`: `AppDbContext`, EF configurations, migrations, repository implementations and the Gemini client.
- `Shared/{Errors,Auth}`: domain exceptions, the global error handler, and reading the current user.

A request goes from the controller to the service, and from the service to a repository interface.
Controllers handle HTTP only. Services hold the business flow.
Features define interfaces, and `Infrastructure/` implements them. Features never reference `Infrastructure/`.

Five rules apply:
1. Only repositories touch `AppDbContext`. Only `Infrastructure/` talks to Gemini or TTS.
2. Repositories never call `SaveChangesAsync`. The service commits once per request, through a small `IUnitOfWork` that `AppDbContext` implements.
3. Repositories are specific, not a generic `IRepository<T>`. Each method is named for its use.
4. Repositories return entities or lists, never `IQueryable`.
5. Business rules are pure functions (for example `WordRules.CanSave`). They are unit-tested without a database.

`IUnitOfWork`, the repository interfaces and `IExampleGenerator` each have one implementation. This is deliberate.
They are the seams that tests replace, and they keep EF Core and Gemini out of the features.

## Alternatives rejected
- **Two projects (Core + Api)**: the compiler would stop Core from referencing EF Core and Gemini. That is part of rule 1 only.
  Rules 2 to 5 still need a code review. For one developer, a second project adds references to manage and little safety.
- **Four-project Clean Architecture (Domain / Application / Infrastructure / Api)**: this was the old roadmap.
  With three features, most changes would touch four projects, and much of the code would only pass calls through.
  Its boundaries pay off with many teams or when infrastructure is swapped often. FleMot has neither.
  Feature folders keep everything about one feature next to each other instead.
- **`DbContext` directly in services**: fewer files. But services would build queries again,
  so business rules and query details would mix, which is the problem described above.
  Services could not be unit-tested without a database.
- **A generic `IRepository<T>`**: it looks like less code. But every feature needs specific queries.
  They end up as `IQueryable` returned to the service, and the query logic leaks out of the repository.

## Consequences
What gets better:
- Each rule lives in one place, and the feature name tells you where.
- Plan limits, such as the standard 10-word limit, are tested in milliseconds without Docker.
- The writes of one request are saved together or not at all.

What it costs:
- More files: each repository has an interface and an implementation.
- A new query needs a new repository method. This is intended, but it adds small methods.
- "Features never reference `Infrastructure/`" is a convention. The compiler does not enforce it, so code reviews must.

Risks we accept:
- A single `SaveChangesAsync` does not prevent races between two requests.
  Two parallel saves can both pass the duplicate check or the limit check.
  A `UNIQUE` constraint on saved words stops duplicates. The race on the limit needs a stronger isolation level
  or a row lock, which the Words sprint decides (`docs/rebuild-plan.md`).
- If the features grow a lot, splitting into projects may become worth it.
  Feature folders make that split easier later, because each folder already has clear dependencies.
