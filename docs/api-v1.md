# FleMot API v1

This is the contract between the backend and every client (the React Native app and the Angular web app).
The API contains no client-specific logic. Error handling follows ADR 0003.

## General rules

**Base path.** Every endpoint lives under `/api/v1`, except `/health`.

**Auth.** Every `/api/v1` endpoint needs a Firebase ID token (`Authorization: Bearer <token>`),
except `GET /api/v1/featured-words`, which is public. A missing or invalid token gives 401 `unauthorized`.

**Registration.** `GET /api/v1/me` creates the user on the first call. It is the only place a user is created.
Every other endpoint that needs a token answers 403 `user_not_registered` while the user does not exist yet.
A client calls `GET /api/v1/me` right after sign-in.

**JSON.** Field names are camelCase. Ids are GUIDs. Dates are ISO 8601 in UTC (`2026-11-29T10:15:00Z`).

**Languages.** Two concepts are always kept apart:
- the learning language: the language of the searched word
- the translation language: the user's own language

Every language is a BCP 47 tag. Today the tags are simple two-letter codes (`fr`, `en`), which are also ISO 639-1 codes.
Learning languages are checked against `SupportedLearningLanguages` in the server config,
and translation languages against `SupportedTranslationLanguages`. ADR 0004 decides the details.
A tag that is not in its list gives 400 `unsupported_language`.

**Plans.** Limits come from the `PlanLimits` config. Their values are not part of this contract.
Today:

| Plan | Saved words | Examples per word | Searches per day |
|---|---|---|---|
| standard | 10 | 2 | 30 |
| premium | unlimited | 4 | 300 |

Clients read the user's limits from `GET /api/v1/me` and never hard-code them.

**Daily search limit.** Each distinct word counts once per day, when a search returns it with 200.
Searching the same word again on the same day does not count.
A spelling mistake counts under the corrected word. When that word is already counted today, a mistake that the example generator
had to correct counts as one more search. Repeating a mistake the server remembers does not count again.
An invalid word also counts once when the example generator had to check it.
A search that the client cancels while the example generator works still counts. A search that ends with 503 does not count.
The day starts at midnight UTC.
After the limit is reached, a word already searched today still returns 200.
New words and new spelling mistakes get 429 `daily_search_limit_reached`.
So a client keeps the search bar open and shows the premium offer only on that error, and only to a standard user.
The premium limit is a fair-use limit against scripts, not a feature. A premium user who reaches it sees "come back tomorrow".

**Versioning.** Adding an endpoint or a response field is not a breaking change. Clients must ignore unknown fields.
Removing or renaming a field, changing its type, or changing a status code is a breaking change and needs `/api/v2`.
An error `code` is never renamed once published.

## Errors
Every error is a ProblemDetails (RFC 9457) with `status`, `title`, `code` and `traceId`. `detail` is optional and is for developers only.
Clients choose the text they show from `code`, never from `detail` or `title`.

```json
{
  "status": 403,
  "title": "Forbidden",
  "code": "save_limit_reached",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

| Status | `code` | When |
|---|---|---|
| 400 | `validation_failed` | A required field is missing or has a wrong format. The response also has the standard `errors` field. |
| 400 | `unsupported_language` | A language tag is not enabled on the server. |
| 400 | `same_language` | The learning and translation languages are the same. |
| 400 | `invalid_word` | The searched text is not a word of the learning language. |
| 401 | `unauthorized` | The token is missing, invalid or expired. |
| 403 | `user_not_registered` | The token is valid, but `GET /api/v1/me` was never called. |
| 403 | `save_limit_reached` | The user's plan does not allow more saved words. |
| 403 | `forbidden` | An authorization rule refuses the request. v1 has no such rule yet. |
| 404 | `word_entry_not_found` | The word entry to save does not exist. |
| 404 | `saved_word_not_found` | The saved word does not exist, or it belongs to another user. |
| 409 | `duplicate_word` | The user already saved this word. |
| 429 | `rate_limited` | Too many requests in a short time. |
| 429 | `daily_search_limit_reached` | The user's plan allows no more searches today. Clients show the premium offer to a standard user. |
| 500 | `internal_error` | An unexpected error. Only the `traceId` helps to find it in the logs. |
| 503 | `service_unavailable` | The example generator is down or too slow. |

A 429 response has a `Retry-After` header in seconds. For `daily_search_limit_reached`, it points to the next midnight UTC.
A saved word of another user gives 404, not 403, so the API never reveals that an id exists.

## Endpoints

### `GET /health`
No auth. It checks that the API runs and can reach the database.

- 200 with the text `Healthy`.
- 503 with the text `Unhealthy`.

### `GET /api/v1/featured-words`
Not built yet: it comes with the web app, its first client.

No auth. Returns a short list of example words for visitors who have not signed in.
The words come from the `FeaturedWords` config, one list per learning language.
Only words already in the shared cache are returned, so this endpoint never calls the example generator.
The number of examples is the one of the standard plan.

Query parameters:
| Name | Required | Meaning |
|---|---|---|
| `lang` | yes | The learning language. |
| `to` | yes | The translation language, usually the device language. |

Example: `GET /api/v1/featured-words?lang=fr&to=en`

200, with `Cache-Control: public, max-age=3600`:
```json
{
  "items": [
    {
      "word": "maison",
      "learningLanguage": "fr",
      "translationLanguage": "en",
      "examples": [
        {
          "text": "La maison est grande.",
          "textLanguage": "fr",
          "translation": "The house is big.",
          "translationLanguage": "en",
          "sense": "house"
        }
      ]
    }
  ]
}
```
If no featured word is cached for the requested translation language, the endpoint falls back to the default translation language
from the server config. Each item's `translationLanguage` always shows the language actually returned, so a client can tell.
Only if the fallback has no cached word either is `items` empty.

There is no user here, so the rate limit counts requests per IP address.

Errors: 400 `validation_failed`, 400 `unsupported_language`, 400 `same_language`, 429 `rate_limited`.

### `GET /api/v1/me`
Returns the current user. The first call creates the user from the token.
A new user gets the default learning and translation languages from the server config.

200:
```json
{
  "id": "3f2b8c1e-6a4d-4c9a-9b1e-2d7f5a0c8e11",
  "plan": "standard",
  "learningLanguage": "fr",
  "translationLanguage": "en",
  "limits": {
    "maxSavedWords": 10,
    "examplesPerWord": 2,
    "searchesPerDay": 30
  },
  "usage": {
    "savedWords": 7,
    "searchesToday": 3
  },
  "createdAt": "2026-11-29T10:15:00Z"
}
```
`plan` is `standard` or `premium`. A limit is `null` when there is no limit.

Errors: 401.

### `PUT /api/v1/me/languages`
Changes the user's learning and translation languages.

Request:
```json
{
  "learningLanguage": "fr",
  "translationLanguage": "en"
}
```

200: the same body as `GET /api/v1/me`.

Errors: 400 `validation_failed`, 400 `unsupported_language`, 400 `same_language`, 401, 403 `user_not_registered`.

### `GET /api/v1/search`
Returns example sentences for a word, with translations.
The examples come from a shared cache. The example generator is called only when the word is not in the cache yet.

Query parameters:
| Name | Required | Meaning |
|---|---|---|
| `word` | yes | The word to search, at most 50 characters after trimming and NFC normalization. |
| `lang` | no | The learning language. Default: the user's learning language. |
| `to` | no | The translation language. Default: the user's translation language. |

The query uses the short names `lang` and `to` to keep URLs short. The response uses the full names.

Example: `GET /api/v1/search?word=maison&lang=fr&to=en`

200:
```json
{
  "wordEntryId": "9c1d4e2a-7b3f-4a8e-8d6c-1f2e3a4b5c6d",
  "word": "maison",
  "correctedFrom": null,
  "learningLanguage": "fr",
  "translationLanguage": "en",
  "examples": [
    {
      "text": "La maison est grande.",
      "textLanguage": "fr",
      "translation": "The house is big.",
      "translationLanguage": "en",
      "sense": "house"
    },
    {
      "text": "Je rentre à la maison.",
      "textLanguage": "fr",
      "translation": "I am going home.",
      "translationLanguage": "en",
      "sense": "home"
    }
  ]
}
```
`word` is the normalized form: trimmed, lowercase and in Unicode NFC.
`correctedFrom` is the text the user typed when the server corrected a spelling mistake, and `null` otherwise. Clients show the correction.
In that case `word` is the corrected word.
`sense` names the meaning used, in the translation language, in 1 to 3 words. It helps with words that have several meanings.
The number of examples depends on the user's plan. `wordEntryId` is the id a client sends to save the word.

Errors: 400 `validation_failed`, 400 `unsupported_language`, 400 `same_language`, 400 `invalid_word`, 401,
403 `user_not_registered`, 429 `rate_limited`, 429 `daily_search_limit_reached`, 503 `service_unavailable`.

### `POST /api/v1/words`
Saves a word to the user's list.

Request:
```json
{
  "wordEntryId": "9c1d4e2a-7b3f-4a8e-8d6c-1f2e3a4b5c6d"
}
```

201, with a `Location: /api/v1/words/{id}` header:
```json
{
  "id": "5a6b7c8d-1e2f-4a3b-9c4d-5e6f7a8b9c0d",
  "savedAt": "2026-11-29T10:20:00Z",
  "word": "maison",
  "learningLanguage": "fr",
  "translationLanguage": "en",
  "examples": [
    {
      "text": "La maison est grande.",
      "textLanguage": "fr",
      "translation": "The house is big.",
      "translationLanguage": "en",
      "sense": "house"
    }
  ]
}
```

Errors: 400 `validation_failed`, 401, 403 `user_not_registered`, 403 `save_limit_reached`, 404 `word_entry_not_found`, 409 `duplicate_word`.

### `GET /api/v1/words`
Lists the user's saved words, newest first.

Query parameters:
| Name | Required | Meaning |
|---|---|---|
| `page` | no | The page number, from 1. Default 1. |
| `pageSize` | no | Items per page, from 1 to 100. Default 20. |

200:
```json
{
  "items": [
    {
      "id": "5a6b7c8d-1e2f-4a3b-9c4d-5e6f7a8b9c0d",
      "savedAt": "2026-11-29T10:20:00Z",
      "word": "maison",
      "learningLanguage": "fr",
      "translationLanguage": "en",
      "examples": [
        {
          "text": "La maison est grande.",
          "textLanguage": "fr",
          "translation": "The house is big.",
          "translationLanguage": "en",
          "sense": "house"
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1
}
```
A page after the last one returns an empty `items` list, not an error.

Errors: 400 `validation_failed`, 401, 403 `user_not_registered`.

### `DELETE /api/v1/words/{id}`
Removes a word from the user's list. The shared word entry stays in the cache.

204 with no body.

Errors: 401, 403 `user_not_registered`, 404 `saved_word_not_found`.

## CORS
CORS only matters for browsers. The native mobile app is not affected.
The allowed origins come from the `Cors:AllowedOrigins` config, so a new origin needs no code change.

| Environment | Origins |
|---|---|
| Production | `https://flemot.com` |
| Development | `http://localhost:4200` (Angular) |

Only the methods `GET`, `POST`, `PUT` and `DELETE` and the headers `Authorization` and `Content-Type` are allowed.

A browser hides most response headers from JavaScript unless the server exposes them.
The API exposes `Retry-After` and `Location` (`Access-Control-Expose-Headers`), so a web client can read the wait time and the new word's URL.
