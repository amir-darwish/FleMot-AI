# 0004. Users keyed by our own id, minimal data, two language concepts from config

- Status: Proposed
- Date: 2026-12-06

## Context
Firebase Auth signs users in. Each token carries a Firebase uid. The backend needs its own user row to store the plan and the languages,
and later to link saved words to a user.

The old MongoDB code kept a first name, a last name, a `role` string and a `wordCount` counter.
It also stored the user's language as a name in English (`"English"`). That value is hard to validate and assumes English names.
It created users through a separate register call, which a client could forget.

FleMot starts with French as the only learning language. English will follow, then maybe more.
Two concepts must stay apart: the learning language (the language of the searched word)
and the translation language (the user's own language). `docs/api-v1.md` already fixes the JSON fields and the error codes.

The app will run in the EU and store personal data. Less stored data means less to protect and less to delete on request.

## Decision
**Identity.** The `users` primary key is our own `Guid`, created in the application with `Guid.CreateVersion7()`.
A version 7 Guid starts with a timestamp, so new rows go to the end of the index instead of random places.
The Firebase uid is stored in a separate `firebase_uid` column with a `UNIQUE` constraint.
Other tables reference `users.id`, never the Firebase uid.

**Minimal data.** A user row holds only:
- `id`
- `firebase_uid`
- `plan`
- `learning_language`
- `translation_language`
- `created_at`, in UTC

No name, no email, no photo. Firebase keeps them, and the app does not use them.
Deleting a user deletes their saved words through a cascade delete (ADR 0002).
The GDPR endpoints (export and delete) come before the public launch.

**Creation.** `GET /api/v1/me` is the only place a user is created. It gets the user by Firebase uid, or creates it.
A new user gets the plan `standard` and the default languages from the config.
Every other endpoint answers 403 `user_not_registered` while the user does not exist.
The race of two first calls is handled in Sprint 6. Until then the `UNIQUE` constraint keeps the data correct.

**Plan.** `enum Plan { Standard, Premium }` is stored as text (`standard`, `premium`).
A user becomes premium only through a manual SQL update for now. The limits per plan come from the `PlanLimits` config, not from the database.
A `CHECK` constraint allows only `standard` and `premium`, so a typo in the manual SQL update is rejected.

**Languages.** A language is a BCP 47 tag. Today every tag is a two-letter code (`fr`, `en`), which is also an ISO 639-1 code.
The `Languages` config section holds four values:
- `SupportedLearningLanguages`, today `["fr"]`
- `SupportedTranslationLanguages`
- `DefaultLearningLanguage`
- `DefaultTranslationLanguage`

The options are validated when the API starts (`ValidateOnStart`).
Each default must be in its list, and the two defaults must differ. A wrong config stops the API at startup, not at the first request.

A tag from a client is compared with its list without regard to case. BCP 47 tags are case-insensitive, so `FR` and `fr` are the same language.
The server stores the tag as it is written in the config, so one language always has one spelling in the database.
A tag that is not in its list gives 400 `unsupported_language`.
A learning language equal to the translation language gives 400 `same_language`.
This check is a pure rule with unit tests (ADR 0001, rule 5).

Adding a language is a config change plus prompt tests. It needs no migration.

## Alternatives rejected
- **The Firebase uid as primary key**: it saves one column. But every foreign key would depend on the auth provider.
  Changing provider, or linking two sign-in methods to one account, would touch every table.
- **Storing the name and the email**: the app does not use them, and Firebase already has them.
  Each stored field is one more thing to protect, export and delete under the GDPR.
- **Language names such as `"English"`**: this is the old code. Names depend on the language they are written in,
  and are hard to validate. A tag is short, stable and standard.
- **A `languages` table in the database**: it allows changes without a restart. But each change would need a migration or an admin screen.
  Languages change a few times a year, so a config change and a deploy are enough.
- **The plan stored as a number**: it saves about 5 bytes per row, under 5% of a row, and no query filters by plan.
  But a number is unreadable in SQL, and reordering the enum would change the meaning of stored rows.
  The manual premium update is also easier with readable text.
- **A separate register endpoint**: this is the old code. A client could forget to call it, and then every call fails.
  A get-or-create on `GET /api/v1/me` needs no extra step from the client.

## Consequences
What gets better:
- Our data does not depend on Firebase. Only one column knows about it.
- The stored personal data is minimal, so a GDPR request is simple to answer.
- A new language needs no migration and no code change outside the prompt.
- A wrong language config fails at startup, where it is easy to see.

What it costs:
- Each request with a token needs one lookup from Firebase uid to user id. The `UNIQUE` index makes it fast.
- `GET /api/v1/me` writes on its first call, so it is not a pure read. It stays idempotent: a second call returns the same user.
- A config change for languages needs a restart of the API.

Risks we accept:
- Removing a language from the config leaves users who still have it stored. Today no language is ever removed.
  If that changes, a data fix goes with it.
- Premium is set by hand until payments exist. The `CHECK` constraint rejects a wrong value, but not a wrong user id.
