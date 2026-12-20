# Gotchas

Bugs we already paid for. Each entry says what went wrong and the rule that prevents it.

## 1. Gemini errors looked like an invalid word (#9)
The old `GeminiService` caught every exception and returned an empty list. A Gemini outage became a 400
"invalid word", and HTTP errors became a raw 500.
It even threw its own `ArgumentException` inside that `try`, so the catch swallowed the invalid-word signal too.
**Rule:** an invalid word and an unavailable service are two different domain exceptions (400 and 503).
Never catch an exception just to return an empty result.

## 2. Search created users as a side effect
The old search endpoint called "register or get user", so a search could create a user row.
**Rule:** a user row is created only by `GET /api/v1/me`. Other endpoints read the user and fail if it is missing.

## 3. Full auth exceptions were printed to the console
The old JWT events used `Console.WriteLine` with the whole exception, which can expose token details.
**Rule:** log through `ILogger` with a short message. Never log tokens or full auth exceptions.

## 4. A plan stated a repo fact without checking it
The first Sprint 3 draft said "no docker-compose.yml exists". Three compose files existed at the repo root.
An independent review caught it before any issue was created.
**Rule:** every fact about the current repo in a plan or doc is checked with a command (`ls`, `grep`, `gh`) before it is written down.

## 5. Local build hides warnings that CI shows (#28)
An incremental `dotnet build` skips unchanged files, so old warnings do not appear.
CI starts from a clean machine and sees every warning, and `-warnaserror` fails the build.
**Rule:** before opening a PR, run `dotnet build -warnaserror --no-incremental` once.

## 6. Removing `?` from a DTO does not stop nulls (#28)
Nullable annotations are compile-time only. `System.Text.Json` still sets a missing field to null,
even when the property is `string`.
**Rule:** keep request DTO fields nullable when the client may omit them, and handle the null once in the service.

## 7. dotnet format needs several passes (#16)
`dotnet format style` fixes only part of the IDE0008 warnings in one run, when several `var` depend on each other.
It also sorts `using` lines, even with `--diagnostics`.
**Rule:** run it until `dotnet build` shows no more warnings, and expect the using changes in the diff.

## 8. A failure test with a malformed connection string passes for the wrong reason (#31)
An unreachable-database test used `"Host:1"`. Npgsql rejects it while parsing, so the test would turn green without testing a refused connection.
**Rule:** a failure test uses a well-formed input that fails for exactly the reason in its name, for example `Host=127.0.0.1;Port=1;...;Timeout=2`.

## 9. PowerShell here-strings and native commands (#31)
In PowerShell a here-string after a command is an argument, not stdin, so `-F -` and `--body-file -` read nothing.
PowerShell 5.1 also breaks an argument that contains double quotes into several arguments.
**Rule:** pipe the text: `@'...'@ | git commit -F -` and `@'...'@ | gh pr create ... --body-file -`. Use a file for non-ASCII text.

## 10. Two copies of the API on Windows (#43)
`dotnet run` failed with MSB3026 "file is locked by FleMot.Api". Another copy of the API was already running in a terminal, and Windows locks a running .exe.
**Rule:** before you build or run the API, check `Get-Process FleMot.Api`. Stop only the process you started, by its id, never every FleMot.Api process.

## 11. A push before the commit made the PR empty (#47)
`git push` ran before `git commit`, so GitHub received a branch equal to `main` and had nothing to compare.
The commit stayed on the local machine only.
**Rule:** commit first, then run `git status -sb`, then push. `[ahead N]` means N commits are not pushed yet.

## 12. We polished code that was deleted five days later (#16)
On 2026-12-01, #16 and two small fixes changed about 240 lines of the old MongoDB code
(explicit types, readonly fields, null defaults) so that CI stayed green.
On 2026-12-05 we learned nobody used the old API, and deleted all of it.
**Rule:** before a rebuild, ask first who still uses the old code. If nobody does, tag it and delete it before building.
If it must stay for a while, exclude it from new style rules in `.editorconfig` instead of fixing it.

## 13. A missing `await` passed the tests (#56)
`SaveChangesAsync` was called without `await` in `UserService`. The tests stayed green, because the local database saved before the request ended.
In production, a failed save would be lost and the client would get 200 for a user that does not exist.
**Rule:** warning CS4014 is a bug. A build with any warning is not done.

## 14. CI failed on a vulnerability the local build did not show (#63)
A new advisory made CI fail with NU1903, because CI runs `dotnet build -warnaserror` and NuGet audit turns the advisory into a warning.
The local build stayed clean, because a no-op restore reuses the old audit result.
**Rule:** when CI reports NU19xx, run `dotnet restore --force` locally before you trust a clean build.

## 15. Set-Content added a BOM to a C# file
In Windows PowerShell 5.1, `Set-Content -Encoding utf8` writes a byte order mark at the start of the file.
The diff showed a change on the first line of `UsersTests.cs` that nobody made.
**Rule:** edit source files with the editor or the Edit tool. If a script must write a file, use `[System.IO.File]::WriteAllText` with `UTF8Encoding($false)`.

## 16. A nullable limit failed open (#89)
`SearchesPerDay` was `int?`, and null meant "no limit". The startup check accepted null.
So a missing or misspelled config key would remove the daily limit, with no error and no log.
Every standard user could then spend Gemini credit without limit.
**Rule:** a limit that protects cost or security is not nullable. A missing key then gives 0, and `ValidateOnStart` rejects it.
