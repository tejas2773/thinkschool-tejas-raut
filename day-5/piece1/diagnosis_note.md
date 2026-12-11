# Diagnosis: slow GET /api/quotes

**Symptom:** `GET /api/quotes?page=1&size=10` took 1.51 s (Jaeger trace `f507635`).

**Evidence:** The HTTP server span lasted 1.51 s. Nearly all of it sat inside
the `GetQuotesPage` custom span (about 1.5 s), yet its only child, the EF Core
`Quotes` query, took just 2.48 ms. The database was not the bottleneck; the time
was spent in service code before the query ran.

**Root cause:** `QuoteService.GetPageAsync` called `Thread.Sleep(1500)`, blocking
a thread-pool thread on every request.

**Fix:** Removed the sleep and kept the `GetQuotesPage` span. Warm requests
now complete in about 5–9 ms.

**Lesson:** A custom span around service work separates application time from database time.
