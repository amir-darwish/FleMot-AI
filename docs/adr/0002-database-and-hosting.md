# 0002. PostgreSQL with EF Core on a small VPS with Docker Compose

- Status: Accepted
- Date: 2026-11-29

## Context
The current backend stores data in MongoDB. That database holds only local test data, so nothing needs to be migrated.

The data is relational. A user has saved words, and each saved word points to a shared word entry in the cache.
The important rules are constraints across rows. A user cannot save the same word twice, and a saved word must point to an existing entry.
Two users who search the same word must share one cache entry.
Issue #12 showed the cost of the current model: the save limit and the duplicate check were not atomic.
These rules are easier to enforce with `UNIQUE` constraints, foreign keys and transactions.

The backend goes online only before the MVP test release (the deploy sprint). The VPS and the domain cost money every month, so they are bought only when a complete MVP exists that people can test.
Until then, the backend runs locally with Docker Compose. The `api` and `db` services are the ones the VPS will run; the deploy sprint adds `caddy`.
The budget is a few euros per month, and one junior developer does both the code and the operations.
The product is also a portfolio project, so the setup must be explainable and reproducible from the repository.
Nobody knows yet if the app will find users. So the first setup must cost as little money and as few steps as possible,
and grow only when real users justify it.

## Decision
The database is PostgreSQL. The backend accesses it through EF Core with the Npgsql provider. Data access follows the rules of ADR 0001.

The schema changes only through EF Core migrations. The API applies pending migrations when it starts.
This is the simplest way while only one API instance runs. If the API ever runs as several instances,
migrations move to a separate step before the deploy, so two instances never migrate at the same time.

Production runs on one small VPS with Docker Compose. One `docker-compose.yml` runs three services:
- `api`: the ASP.NET Core backend.
- `db`: PostgreSQL, with a pinned major version tag (never `latest`) and its data in a named volume.
  The tag is pinned because a new major version cannot read the old data files. It needs a dump and a restore.
  Its port is not published. Only the `api` container reaches it, on the Compose network.
- `caddy`: the reverse proxy. It is the only service with public ports (80 and 443), and it gets HTTPS certificates for flemot.com automatically.

The VPS accepts SSH with keys only, and a firewall allows only SSH, HTTP and HTTPS.
A public server gets password-guessing attempts within minutes, and both settings are free.
Secrets (the connection string, the Gemini key) live in a `.env` file on the VPS with `chmod 600`. That file is never in git.
Docker logs are capped with `max-size` and `max-file`, because a full disk stops PostgreSQL.

Backups start simple:
- A nightly cron job runs `pg_dump` inside the `db` container and compresses the result with gzip.
  The last 7 daily dumps are kept on the VPS. They protect against our own mistakes, such as a bad migration.
- The VPS provider's automatic server backups are turned on. They keep a copy outside the VPS disk with no extra code or account.
- One restore of a dump into an empty database is tested, and the steps are written in `docs/runbook.md`.
  A backup counts as working only after that restore test has passed.

Before the public launch with payments (roadmap step 4), or earlier if real users depend on the app,
the backups move to encrypted copies at a second provider, with an upload key that cannot delete.

Until cutover, MongoDB runs next to PostgreSQL, so the old endpoints keep working. At cutover, MongoDB, its packages, its config and its container are removed.

## Alternatives rejected
- **SQLite**: it needs no server, which is attractive for a small app. But it allows only one writer at a time,
  and the file lives inside one container, so a second API instance cannot share it.
  EF Core migrations on SQLite also cannot do many table changes, such as dropping a column, without rebuilding the table.
  PostgreSQL costs nothing more on the same VPS and removes these limits.
- **Staying on MongoDB**: it would avoid learning EF Core migrations. But the important rules are relational,
  and #12 showed how easy it is to get them wrong without constraints and transactions.
  Since the MongoDB data is only test data, switching now costs almost nothing. Switching later would mean a real migration.
- **A PaaS (Azure App Service, Render, Railway, etc.)**: it would remove most of the operations work.
  But a managed database plus an app service costs several times the price of a small VPS, and free tiers sleep or expire.
  Moving to another provider later would also mean rewriting the deployment.
  Compose does not tie the app to one provider: the same setup runs on any host that has Docker.

## Consequences
What gets better:
- The database enforces the key rules: `UNIQUE` constraints, foreign keys with cascade delete, and transactions.
- Local development, integration tests (Testcontainers) and production use the same PostgreSQL major version.
- The hosting cost stays fixed and low, and the whole setup lives in the repository.

What it costs:
- The developer is the operator: OS updates, disk space and the backup job are manual work.
  Caddy renews certificates by itself, but a failed renewal must still be noticed.
- EF Core migrations must be written and reviewed with care, because a bad migration can lose data.
  Since they run at startup, a failing migration stops the API from starting.
- The provider's server backups add a small monthly fee.
- MongoDB and PostgreSQL run side by side until cutover, which means two databases to configure for a while.

Risks we accept:
- The VPS is a single point of failure. If it goes down, the app is down until it is restored from a backup.
  The uptime monitor on `/health` makes that visible quickly.
- A deploy restarts the `api` container, which causes a few seconds of downtime. This is acceptable at the current scale.
- At most one day of data can be lost, because backups run nightly.
- All copies stay with one provider. If that account is lost or broken into, the backups can be lost too.
  We accept this while the app has no real users, and fix it before the public launch, as described above.
