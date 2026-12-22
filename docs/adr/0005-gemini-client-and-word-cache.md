# 0005. Gemini at search time, behind a shared word cache

- Status: Accepted
- Date: 2026-12-17

## Context
A search returns example sentences for a word, with translations into the user's language.
The old code called Gemini on every search. It put the API key in the URL (issue #10), hard-coded the model,
wrote the prompt in French, put the raw word into the prompt, and found invalid words by searching the answer for "error".

Most users search the same common words. Calling the model for each search repeats the same work and the same cost.
The answer for a word should also be the same for everyone, so a bad answer can be found and removed once.
Learners also make spelling mistakes, most often missing accents ("ecole" for "école").

We tested the prompt by hand in Google AI Studio. Each test sent all its words in one call.
- 10 words: common words, homonyms (avocat, livre, son), an inflected form (allais), a multi-word expression (pomme de terre) and two non-words.
  gemini-3.5-flash-lite made about 4 errors in 32 examples, including a wrong gender for "livre" (pound).
  A clearer prompt fixed the errors the prompt caused, but not these. gemini-3.8-flash made no error with the same prompt.
- 9 inputs with spelling mistakes, rare or inflected words, an English word and an ambiguous word (peche).
  The model corrected clear mistakes, and corrected no valid word. It returned no correction when it was unsure.
- The same first words with low thinking: no meaning or grammar error, and two small style issues.

At the paid prices from January 2027, the low-thinking call cost about $0.016 for 9 words with examples,
so about $0.002 per word. Medium thinking cost about twice as much, for the same quality on these words.

The Gemini API terms allow only paid services for apps used in the EEA, Switzerland or the UK. FleMot's users are in France.

## Decision
**Model and API.** The search calls `generateContent` with `gemini-3.8-flash` on the paid tier, with low thinking.
The model name and the thinking level live in the Gemini options, not in code.
The client is a typed `HttpClient`: the API has one endpoint we use, so an SDK package adds a dependency for little gain.
The API key goes in the `x-goog-api-key` header. It comes from user-secrets or an environment variable, and is never logged.
A Google budget alert and a quota cap are set on the key. Each call has a timeout from config.

**Prompt and output.** The prompt is built from the learning and translation languages, never a hard-coded language.
It has a `prompt_version`. The word goes in only after the pre-filter, fenced as data.
This stops a search text from acting as an instruction to the model.
The answer is structured JSON from a response schema: `isValidWord`, `correctedWord` and 4 examples,
each with a text, a translation and a short sense label.
A pure rule checks the answer: 4 examples and no empty field.
An outage, a timeout or an answer that fails the check gives 503 `service_unavailable`.
Tokens from `usageMetadata` are logged.

**Spelling mistakes.** When the word is not valid, the model may return `correctedWord`, the word the user clearly meant.
It returns null when it is unsure or when several words are likely. The examples are then for the corrected word, in the same call.
The corrected word is model output, so it goes through the same normalization and pre-filter as user input.
If it fails them, or if it is null, the search gives 400 `invalid_word`.
The entry is cached under the corrected word. The response returns the corrected word with `correctedFrom`, the text the user typed,
so the client can show "Showing results for école". A correction is never hidden.

**Shared word cache.** A `word_entries` table holds one entry per word and language pair:
- `id`, a Guid v7, which clients use to save a word
- `word`, normalized: trimmed, lowercase, Unicode NFC, typographic apostrophe mapped to a plain one
- `learning_language` and `translation_language`
- `examples`, as `jsonb`
- `model` and `prompt_version`
- `created_at`, in UTC

`UNIQUE(word, learning_language, translation_language)` is the cache key. The model and the prompt version are not part of it.
Otherwise, a new model or prompt would create a second entry for every word and pay for it again.
The two columns only show which entries to regenerate.
The cache is read first. Gemini is called only on a miss. Hits and misses are logged.
Gemini always generates 4 examples. The response cuts them to `ExamplesPerWord` from `PlanLimits`.
Invalid words and corrections are remembered in the memory of the API for 7 days, not in this table (Sprint 6B).

**Two first searches of one word.** Both may miss and both may insert.
The second insert breaks the unique constraint. `IUnitOfWork` turns that into a domain exception (ADR 0003),
and the service re-reads the entry the first insert saved.
No raw `ON CONFLICT` SQL: the database access stays in EF Core, and conflicts are handled in one place (ADR 0001, ADR 0003).

**Bad entries.** During the closed beta, we check new entries and delete a bad one with SQL.
The next search is then a miss and generates a new entry. A public launch needs a report button and a review queue first.

**Later.**
- Sprint 6B: the daily limit, the rate limit per user, and caching invalid words.
  Each invalid word and each correction ("bonjourr" to "bonjour") is remembered per learning language, in `IMemoryCache`.
  The same mistake then gets its answer with no Gemini call.
  Both expire after 7 days. A wrong verdict blocks a real word for everyone, so it must correct itself.
  `word_entries` is read first, so a wrong verdict never hides a saved word.
  An invalid word that Gemini had to check counts toward the daily limit, so it cannot be used to spend the budget for free.
  A new misspelling of a word already counted counts as itself. Otherwise new mistakes could spend the credit without reaching the limit.
  Once the Gemini call starts, a client that leaves does not cancel it. The answer is saved and counted,
  so the same word cannot be paid for and cancelled again and again (#97).
  `DailySearchCounter` counts each user's distinct words per UTC day in the memory of the API, not in a table.
  It keeps only the words of the current day, and only in memory, so no search history is left to delete.
  It must move to a table before a second API instance runs, because each instance would count alone.
  The rate limit allows 20 searches per minute for each user, cache hits included. It uses the built-in ASP.NET Core limiter.
  It stops scripts that search in a loop, before any database or Gemini call.
  The number is an estimate, because we have no usage data yet. It lives in config, so changing it needs no code change.
  The window is fixed: the counter goes back to 0 when the minute ends. The counters are in memory, so they also need one API instance.
- Before premium is sold: a cooldown after many invalid words. Until then, the daily limit covers them:
  30 new words for standard, and 300 for premium as a fair-use limit.
- Issue #75: how to pre-seed the cache before launch.
- After #75, and only with a full word list: guessing a correction before Gemini, for mistakes never seen before.
  Without a full word list, a valid word that is not cached yet could be "corrected" into another word.

## Alternatives rejected
- **gemini-3.5-flash-lite**: cheaper per word, but it made a gender error a learner would memorize.
  The cache means each word is paid once, so quality matters more than the price per call.
- **Medium thinking**: twice the cost, and no better on our test words.
- **The Gemini free tier**: the terms forbid it for apps used in the EEA. On the free tier, Google also uses prompts to improve its products.
- **The Interactions API**: Google recommends it, but it stores requests by default. `generateContent` is fully supported and does not.
- **Another provider, such as DeepSeek**: maybe cheaper, but not tested for quality. It adds a second key and other terms to check.
  `IExampleGenerator` keeps this open: a new provider is one new class.
- **A suggestion only ("Did you mean école?")**: it needs a second call and an extra tap.
  An automatic correction that is always shown gives the same safety in one call.
- **Sentences shared per word, with translations added on demand**: no wasted translations, but two kinds of prompts
  and concurrent updates of one row. Today there is one translation language, so it brings nothing yet.
- **A status column (generated, approved, rejected)**: useful with a review queue. During the closed beta, deleting a bad entry is enough.
- **A table for invalid words and corrections**: it survives a restart, and one row can be deleted with SQL.
  But it needs a migration, conflict handling and expired rows, to save about $0.002 per word after a restart.
  It becomes the better choice with several API instances or a review queue.
- **A sliding window for the rate limit**: it stops a burst of up to 40 searches around the end of a minute.
  But it allows the same number of searches over a day, and it needs one more setting. The burst costs a few cents at most.
- **A lemma column or an alias table** (allais to aller): it would share examples across forms.
  But the model would have to give the lemma, and a wrong lemma would mix entries. The sense label covers homonyms for now.

## Consequences
What gets better:
- A common word costs one Gemini call in total, not one per search.
- Everyone sees the same examples for a word, so a bad entry is fixed once.
- A spelling mistake still gives examples, in one call, and the user sees the correction.
- The key never appears in a URL or a log.
- Tests use a fake `IExampleGenerator`, so CI needs no key and pays nothing.

What it costs:
- About $0.002 per new word at the prices from January 1, 2027.
- The first search of a word waits for Gemini. Later searches read the database.
- After a restart, each remembered mistake calls Gemini once more.
- A new translation language needs its own entries, so each word is generated again for it.

Risks we accept:
- A bad entry stays until we find it. The tests covered fewer than 20 words, so the real error rate is unknown.
- A wrong correction gives examples for another word. The user sees `correctedFrom` and can search again.
- Low thinking may be weaker on hard words than our tests show. The thinking level is in config, so raising it needs no code change.
- A changed prompt leaves old entries on the old version. Regeneration comes later, if needed.
- After a restart, the daily count starts again at 0, so a user can get up to one more day of searches.
  That costs at most about $0.06 per standard user (30 new words).
- One wrong verdict cannot be removed alone. A restart clears all of them, or it expires after 7 days. Each verdict is logged, so it can be found.
- After a restart, a user at the daily limit can get 429 for a misspelling of a word already counted. The correct spelling still works.
- Concurrent requests can pass the daily limit check together, so a user can go a little over the limit.
  The rate limit keeps this small. A lock would make every search slower to save a few cents.
- A 503 does not count toward the daily limit, even when Gemini was paid for a bad answer.
  Only the rate limit, the quota cap and the prepaid credit bound that cost.
- Several requests for the same new word can each pay for a call before the first one saves it, and they count once.
  The rate limit and the daily limit keep this small. After the save, the word is a cache hit.
- The model may be shut down one day. Its name is in config, and each entry stores the model that made it.
