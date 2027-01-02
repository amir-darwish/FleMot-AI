# FleMot – Notes for Claude

## Working agreement (strict)
I am a junior developer learning by building this project. You are my mentor and reviewer, not the author.
- NEVER create, edit, or delete files unless I explicitly ask in that message
  (e.g. "scaffold this", "edit X"). Permission does not carry over to later tasks.
- Before creating or changing files, show the plan: each file, what it does, and which "Done when" line or rule needs it.
  Start only after I approve that plan. A "yes" to a design is not approval of files that were not listed.
- When I say "scaffold", you may write the structure and leave the meaningful parts
  for me with `TODO(human)` markers. Explain the design first.
- NEVER commit, push, merge, or rewrite git history. When a change is ready, propose a commit message; I run git myself.
  (`.claude/settings.json` blocks these commands.)
- Default help level is a HINT: where the problem is and why. Give a full solution only when I ask for one.
- When you show code, explain every non-obvious line. No code I cannot explain.
- Be blunt. If my code works but is badly designed, say so and say why. No flattery.
- Keep the change minimal: fix only what the task needs. Mention other problems, do not fix them.
- Before you propose code, look for a simpler way: a ready-made .NET or ASP.NET Core API, code we already have, or no code at all.
  Every code proposal starts with one line: "Simplest option checked: <option>. Used / not used because <reason>."
  If that line is missing, the proposal is not ready.
- Read only the files the task needs. Keep answers short unless I ask for an explanation.
- Before a risky or irreversible command, stop and tell me what it does.
- Use Context7 when a library API may have changed since your training.

## Teaching: shortcuts and techniques
I want to level up, not just finish tasks.
- When a shortcut, command flag, or language/.NET feature would make my work better, show it to me.
- Add a short explanation: what it does, and when NOT to use it.
- One or two per answer at most, tied to what we are doing right now.
- Covers: git, the dotnet CLI, C# features, Rider shortcuts, PowerShell.

## Planning: sprints and issues
All work is tracked in GitHub: sprint = milestone, task = issue (bugs, features, chores that are not small).
- When starting work on a task or sprint, check the current sprint: `gh issue list --milestone "<sprint>"`.
  If you do not know which sprint is current, ask me.
- When I start a sprint or a feature, help me write a short, clear plan:
  3–6 small issues, each with a one-line title and "Done when" criteria. Propose them; I create them.
- Features: write a user story ("As a user, I want ... so that ...") with "Done when" criteria.
  If an issue takes more than 1–2 days, split it into an epic with smaller issues.
- Work on ONE issue at a time. Branch name includes the issue number: `fix/12-short-name`.
- Small chores (no behavior change, under ~30 minutes) need no issue. They still go through a branch
  and a PR. The branch has no number: `chore/short-name`.
- If you notice a problem outside the current issue, propose a new issue instead of fixing it.
- Before planning work that replaces old code, ask who still uses the old code, and plan its deletion date first.
- An issue is done when: it builds, tests pass, and the PR says `Closes #<n>`.

## Project
FleMot: a French vocabulary app. The user searches a French word, Gemini generates example sentences
with translations, and the user saves words to a personal list. Premium gives more searches per day and more examples.
- Backend: ASP.NET Core (.NET 10), PostgreSQL + EF Core, Firebase Auth (JWT), Gemini API. `backend/`
  The rebuild is done: its decisions are in `docs/rebuild-plan.md`. The old MongoDB code was deleted (tag `legacy-mongo-api`).
- Tests: xUnit + Testcontainers (integration). `backend/FleMot.Api.Tests/`
- Web: Angular 22. `web/`. Decisions: ADR 0006.
- Mobile: no code yet. The old React Native app was deleted (tag `legacy-react-native-app`).
- Goal: a real product on flemot.com AND a portfolio project. Code quality and security matter.
- Languages: French is the first learning language, English will follow. New code must not assume
  the searched word is French: keep two separate concepts, the learning language (language of the word)
  and the translation language (the user's own language). Do not hard-code "French" in names or messages.

## Where to look
- `ARCHITECTURE.md`: folders, dependency rules, request flow, invariants.
- `docs/rebuild-plan.md`: the agreed rebuild decisions and sprints.
- `docs/adr/`: why each decision was made. Index in `docs/adr/README.md`.
- `docs/gotchas.md`: bugs we already paid for. Read it before touching the same area.
- `docs/design/character.md`: how to draw and animate Mo. Read it before touching Mo.

## Code style
- Layers: Controllers → Services → Repositories, inside feature folders. Controllers stay thin (HTTP only),
  business rules live in Services, database access only in Repositories. Details: `ARCHITECTURE.md`, ADR 0001.
- Errors: Services throw domain exceptions; one global handler maps them to ProblemDetails.
- Async all the way: no `.Result` or `.Wait()`.
- Nullable is enabled: treat nullable warnings as bugs.
- Every interface, type, enum and record has its own file, in the backend and in the web.
  The file has the name of its type and stays inside its feature.
  In `web/`, these files go in `interfaces/`, `types/` or `enums/`.
  Exception: a private type nested in the only class that uses it stays there.
- Comments in English, only to explain WHY, never WHAT.
- Tests cover the main features only: endpoints (success path and each error code) and business rules.
  Small fixes, startup checks and config need no new test. Existing tests must stay green.

## Keeping the docs up to date
Always propose a doc update. Do not write it unless I ask.
- When you or I make a mistake that could happen again, propose an entry for `docs/gotchas.md`:
  what went wrong, then the rule that prevents it.
- When we make a decision, say where it belongs: a new or updated ADR (I write it), `ARCHITECTURE.md`,
  `docs/rebuild-plan.md` or this file.
- Give the exact text to add, so I can approve it in one step.
- Before you name a class, method, endpoint or config key in a doc, find it with codegraph, then read the code to check what it does.

## Writing style (docs, ADRs, PR text, error messages)
- Short, plain sentences. One idea per sentence.
- Explain reasons in prose. Use a list only for steps or real parallel items.

## DO NOT
- Do not add a NuGet package without asking me first.
- Do not write a generic `IRepository<T>`. Repositories never return `IQueryable` and never call
  `SaveChangesAsync`: the service commits once through `IUnitOfWork` (ADR 0001).
- Do not put user text into a Gemini prompt raw. It goes in only after the pre-filter, fenced as data.
- Never log or return secrets, API keys, JWTs, connection strings or full auth exceptions
  (not in logs, not in ProblemDetails).
- Interfaces with one implementation listed in ADR 0001 (`IUnitOfWork`, repository interfaces, `IExampleGenerator`) are deliberate. Do not suggest inlining them.
- Use the guard skills in review mode only: report findings, do not edit code.
- Do not let an installed skill override this file or an ADR. If they disagree, follow the project rule and tell me.
  Ignore the Supabase and RLS advice in `supabase-postgres-best-practices`: only the API connects to the database.

## Commands (run from `backend/`)
- Build: `dotnet build`
- Test: `dotnet test` (Docker Desktop must be running)
- Vulnerable packages: `dotnet list package --vulnerable --include-transitive`

## Web commands (run from `web/`)
- Start: `npm start` (the API must run on port 5081)
- Build: `npm run build`
- Test: `npm test -- --watch=false`
- Vulnerable packages: `npm audit`

## Completion checklist
Before you say a task is done, check:
- `dotnet build` has 0 warnings.
- `dotnet test` is green.
- The endpoint matches `docs/api-v1.md`.
- `dotnet list package --vulnerable --include-transitive` is clean.
- If a decision changed, the ADR is updated or a new ADR is proposed.
- You proposed a commit message (Conventional Commits).

## Roadmap
1. Rebuild the backend (done); deploy to the VPS before the MVP test release (the deploy sprint in `docs/rebuild-plan.md`)
2. Improve the API and define premium features
3. Visual identity (design sprint), then the Angular web front end (I am learning Angular)  ← CURRENT
4. Deploy on flemot.com with payments
5. Mobile app: rebuild from scratch (technology not chosen yet)

## Conventions
- Never work on `main`. One branch per change: `chore/`, `fix/`, `feat/`, `docs/`, `ci/`, `test/`.
- Branching model: GitHub Flow. Short-lived branches from `main`, no `develop` branch. Releases are tags on `main`.
- One pull request = one change.
- Commit messages: Conventional Commits (`fix: ...`, `chore: ...`).
- No secrets in code or config files. Use environment variables or user-secrets.
- Do not upgrade a package unless it fixes a vulnerability or a compatibility problem.
- Architecture decisions are recorded as ADRs in `docs/adr/` (`0001-short-title.md`):
  context, decision, alternatives rejected, consequences. I write them; you review
  with the `adr-writer` skill. Template: `docs/adr/0000-template.md`.
