# Gotchas

Bugs we already paid for. Each entry says what went wrong and the rule that prevents it.

## 1. Gemini errors looked like an invalid word (#9)
The old `GeminiService` caught every exception and returned an empty list. A Gemini outage became a 400
"invalid word", and HTTP errors became a raw 500.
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
