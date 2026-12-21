Implement Day 13 Piece 1 of my Thinkschool training.

Working directory:
D:\thinkschool\day-13\piece1

TASK:

Day 13 — Signals + zoneless + standalone

Build an Angular 21 standalone application against my
existing Week-1 .NET Quotes API.

The objective is to demonstrate Angular signals,
computed values derived from two signals, effects,
modern template control flow, dependency injection
and zoneless change detection.

ACTUAL VERIFIED API CONTRACT:

Endpoint:
GET http://localhost:5205/api/quotes?page=1&size=10

No authentication is required.

Both page and size parameters are mandatory.

The API returns a direct JSON array.

Actual response sample verified through Postman:

[
  {
    "id": 1,
    "author": "Author_1",
    "text": "Performance test quote 1",
    "createdAt": "2026-12-18T06:09:14.1988029"
  },
  {
    "id": 2,
    "author": "Author_1",
    "text": "Performance test quote 2",
    "createdAt": "2026-12-18T06:18:20.8923035"
  }
]

Exact field names and types:

- id: number
- author: string
- text: string
- createdAt: string

Do not assume a response wrapper such as items,
data or totalCount.

IMPLEMENTATION REQUIREMENTS:

1. Angular Application

- Create an Angular 21 application inside a new
  quotes-ui folder within day-13/piece1.
- Check Node.js and Angular CLI compatibility first.
- Use Angular CLI 21 for scaffolding without changing
  my globally installed Angular CLI.
- Use standalone components.
- Do not create NgModules.
- Use zoneless change detection.
- Do not add Zone.js.
- Do not enable routing or SSR.
- Prevent Angular CLI from initializing a Git repository.

2. API Integration

- Create a Quote interface matching the verified
  API response.
- Create a QuotesService using inject(HttpClient).
- Configure provideHttpClient().
- Fetch quotes using /api/quotes?page=1&size=10.
- Use an Angular development proxy targeting
  http://localhost:5205.
- Do not modify the existing backend.

3. Signals and Computed

Create two primary signals:

- quotes: stores the quotes received from the API.
- searchTerm: stores the user's search input.

Create a computed signal named filteredQuotes that:

- Depends on both quotes and searchTerm.
- Filters quotes by text only.
- Performs case-insensitive matching.
- Returns all fetched quotes when the search is empty.
- Automatically updates when either signal changes.

Search should operate only on the fetched quotes.

4. Effect

- Use effect() to log the number of matching quotes
  whenever the filtered result changes.
- Do not use effect() to calculate derived state.
- Use computed() for derived state.

5. Modern Template Control Flow

- Use @for to render filtered quotes.
- Use track quote.id for stable identification.
- Display quote text and author.
- Use @if to display a no-matching-quotes message.
- Use @switch to handle loading, success and error
  states.
- Handle an empty API response appropriately.
- Display the number of matching quotes.

6. Dependency Injection

- Use inject() for dependency injection.
- Do not use constructor-based dependency injection.

7. UI

Keep the UI simple and minimal.

Include only:

- Page heading
- Search input
- Matching quotes count
- Quotes list
- Loading, empty and error messages

STRICT SCOPE RESTRICTIONS:

- Only create or modify files inside the new
  day-13/piece1/quotes-ui folder.
- Do not modify any existing backend files.
- Do not modify existing Markdown files.
- Do not modify database files or environment files.
- Do not change existing API behaviour.
- Do not implement authentication.
- Do not implement CRUD operations.
- Do not implement pagination controls.
- Do not introduce additional features.
- Do not install unnecessary third-party libraries.
- Do not introduce unnecessary architecture.
- Do not add advanced styling.
- Do not create submission or interview notes yet.
- Do not expose secrets.

GIT AND GITHUB RESTRICTIONS:

- Do not execute Git commands.
- Do not initialize a Git repository.
- Do not perform any GitHub operations.
- Do not create, modify, trigger or rerun GitHub Actions.
- Do not interact with CI/CD pipelines.
- Do not create branches, commits or pull requests.
- Do not push, pull or fetch.
- Do not use GitHub CLI, GitHub APIs or GitHub MCP tools.

AFTER IMPLEMENTATION:

1. Run the Angular build to check compilation.
2. Report the Angular version used.
3. Show the generated project folder structure.
4. Provide the complete generated source code verbatim
   for the standalone component, HTML template,
   service, interface, application configuration,
   proxy configuration and relevant bootstrap files.
5. Explain how each exercise requirement is satisfied
   with file and line references.
6. Provide the exact commands to run the Angular app.
7. Provide a manual verification checklist.
8. Clearly distinguish what you actually verified
   from what remains unverified.

Do not intentionally introduce any mistakes.
Do not fabricate verification results.
Do not claim browser testing unless actually performed.

Stop after implementation and reporting.
Wait for my next instruction before making further changes.