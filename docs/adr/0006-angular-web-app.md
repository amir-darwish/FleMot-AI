# 0006. Angular web app, rendered in the browser, with signals and plain CSS

- Status: Accepted
- Date: 2026-12-25

## Context
FleMot needs a website. One developer builds it, and is learning Angular at the same time.
The site runs on the same small VPS as the API (ADR 0002).

Search, saved words and trending topics are for signed-in users only, so search engines cannot index them.
We do not expect trending topics to bring visitors from Google.

The visual identity is ready: the colors, fonts and sizes are in `docs/design/tokens.md`, with a day and a night mode.
The interface uses the user's own language: Arabic, Dari, English, German or Spanish.
Arabic and Dari are written from right to left, and the French sentences from left to right, on the same screen.

The current React Native app will be deleted and rebuilt later, so it does not influence this choice.

## Decision
**Framework.** The website is an Angular app. The reasons are personal, not technical:
the developer wants to learn Angular on a real product, and the jobs they aim for ask for it.

**Rendering.** The pages are built in the user's browser. The build produces static files, and Caddy serves them.
No Node.js process runs in production.
The site and the API share one address, so there is no CORS (`docs/api-v1.md`).

**Code structure.** The website lives in `web/`, in this repository. The code is grouped by feature, like the backend (ADR 0001).
A feature folder holds its screens, its API types and one service. The service keeps the shared data and calls the API.
A screen never calls the API itself, so the errors and the data of a feature are handled in one place.

**Shared data.** Data that several screens need lives in an Angular service, in signals.
Only the service changes its data, so a wrong value has one place to look for. It exposes read-only signals, and a screen asks for a change by calling a method of the service.
The service replaces an object or a list instead of changing it in place, because a signal only notices a new reference.
Data that one screen needs stays in that screen.

**API types.** We write the TypeScript types by hand from `docs/api-v1.md`. The API has six endpoints, so a generator adds a tool for little gain.
A pull request that changes an API response changes the matching type too.

**Sign-in.** The Firebase JavaScript SDK is used directly, inside one service. No other file imports Firebase.
One HTTP interceptor adds the token, and only to URLs that start with `/api/`. These have no domain, so they always go to our own site.

**Styles.** We write plain CSS, with no component library and no CSS framework.
The design tokens are CSS variables in one global file. Night mode gives the same variables other values.
A component never contains a color value: every color comes from a variable, so night mode reaches every screen.
The drawings of Mo are the exception. They contain fixed colors, except the limbs and the accent, which follow the text color (`docs/design/character.md`).
Left and right spacing uses logical properties, such as `margin-inline-start`, so it follows the text direction.
Controls start from native HTML elements. Angular Aria is added only when a native element is not enough.

**Interface languages.** There is one build for all languages, and one JSON file of texts per language.
The app loads the file of the chosen language, so changing the language does not reload the site.
A component never contains interface text: every text comes from these files.
CI checks that all language files have the same messages, and that each plural message has every form its language needs.
The browser's `Intl` API formats numbers and dates, and picks the plural form: Arabic has six, English has two.
If the device language is not supported, the interface starts in English.
The page's `lang` and `dir` attributes follow the interface language.
A text in another language, such as a French sentence, sets its own `lang` and `dir`.

**Tests.** Vitest covers the main features only: the services and the important screens, with a fake API. CI runs them on every pull request.

## Alternatives rejected
- **React**: a good choice with no technical fault for this project. It does not serve the goal of learning Angular for work.
- **Server-side rendering**: it helps public pages in search engines, but our main screens are private.
  It adds a Node.js process to run, update and watch on the VPS.
- **NgRx Store**: useful for a large team with a lot of connected data. We share little: the user, their languages, their usage and their saved words.
  It adds concepts to learn before the first screen works.
- **Angular Material**: ready components, but with Google's look. Changing them to match our design costs more than building our few components.
- **Tailwind**: fast for people who know it, but it is one more thing to learn next to Angular. Our tokens already give the sizes and colors.
- **Angular's built-in i18n**: it creates one version of the site per language, each in its own folder.
  Changing the language reloads the site, and Caddy must send each user to the right folder.
- **A separate file for API calls in each feature**: a cleaner split, but it doubles the files for six endpoints.
- **Types generated from OpenAPI**: they show a mismatch at build time, but they add a build step. Worth another look when the API grows.
- **AngularFire**: it wraps many Firebase products, and we use only sign-in. It is one more package to wait for at each Angular upgrade.
- **Browser tests of the whole journey**: they need the API, a database and a test sign-in. We decide again before the launch.

## Consequences
What gets better:
- Caddy is already planned in front of the API (ADR 0002), so the website adds no new process to maintain.
- A color changes in one place, for both modes.
- Shared data has one owner, so two screens cannot show different values.
- A new interface language is one more JSON file, plus its review by a fluent speaker.

What it costs:
- We build and test our own buttons, cards and fields, including keyboard use.
- Loading the texts needs a small service of our own, or a library chosen later.
- The first visit shows content only after the JavaScript has loaded.

Risks we accept:
- Learning Angular may delay the launch. We accept the delay and keep the launch features.
- Search engines may index the public welcome page less well. If that matters later, `@angular/ssr` can prerender that page alone at build time.
- No library enforces the rules on shared data, colors and texts. Code review is the only protection.
- A hand-written type can differ from the real API response. TypeScript does not check the data at run time, so only tests by hand find it.
