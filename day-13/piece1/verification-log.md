# Day 13 · Piece 1 — Verification log

I tested the Angular app against my Week-1 Quotes API. In DevTools, I confirmed that `GET /api/quotes?page=1&size=10` returned an array of 10 quotes with `id`, `author`, `text` and `createdAt`.

## What I tested

| Test | What I observed |
| --- | --- |
| API data changed | With the search box empty, the API response updated the `quotes` signal. The `effect()` logged the `filteredQuotes()` count changing from 0 to 10. |
| Search changed | I typed `xyz` while the same 10 quotes were loaded. Changing `searchTerm` reduced the count from 10 to 0. The UI showed “No quotes match "xyz".” |
| API returned an empty list | I temporarily requested `page=999999&size=10`. The API returned `[]` and the UI showed “No quotes available.” |

## Mistake I caught and had Claude fix

With the API running, I requested `page=1&size=0`. The API returned HTTP 400, but the UI suggested checking whether the API was running. Claude had used the same message for every failure.

I asked Claude to distinguish HTTP 400 from other failures. It added an `invalid` state to the existing `@switch`. I retested both cases.

- With `size=0`, I saw “Invalid page or size value.”
- With the backend stopped, I saw “Could not load quotes. Please try again.”

## What would break if the API changed?

Renaming `text` to `quoteText` would leave the quote text blank and cause a non-empty search to fail when it calls `toLowerCase()` on `undefined`. Renaming `id` would leave `track quote.id` without a unique key. Wrapping the array in `{ "items": [...] }` would break filtering and list rendering until the service extracted `items`.
