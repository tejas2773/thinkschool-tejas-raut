# Day 11 · Piece 1 — Profiling a slow endpoint

I profiled `GET /api/quotes/slow` against 50,000 active quotes in SQL Server. The endpoint returns a count for each of 100 authors, with 500 quotes per author.

## Baseline under load

I ran `k6 run .\load-test.js` locally with 10 virtual users for 60 seconds.

| k6 metric | Result |
|---|---:|
| p50 (median HTTP request duration) | **19.61 s** |
| p99 (HTTP request duration) | **21.51 s** |
| Completed requests | 34 |
| HTTP 200 responses | 34 |
| Failed requests | 0 |

With only 34 completed requests, p99 is a rough estimate.

## Offending SQL

SQL Server execution statistics showed 101 queries during a single request.

**Once per request**, EF Core fetched the distinct authors.

```sql
SELECT DISTINCT [q].[Author]
FROM [Quotes] AS [q]
WHERE [q].[IsDeleted] = CAST(0 AS bit);
```

**Once per author**, EF Core executed the following count query with a different `@author` value. SQL Server recorded 100 executions.

```sql
SELECT COUNT(*)
FROM [Quotes] AS [q]
WHERE [q].[IsDeleted] = CAST(0 AS bit)
  AND [q].[Author] = @author;
```

## Actual execution plan

I ran the count query separately with `@author` set to `N'Author_1'` and declared as `nvarchar(4000)`.

![Actual plan showing a clustered index scan of 50,000 rows, a filter passing 500 rows and a stream aggregate returning one count](execution-plan.webp)

SQL Server scanned 50,000 rows in `PK_Quotes`. The filter passed 500 matching rows to the aggregate, which returned a count of 500. A separate run of the same query with `STATISTICS IO` enabled recorded 877 logical reads and 0 physical reads.

## Two biggest problems

1. **N+1 queries.** After fetching the author list, the C# loop awaited a separate `CountAsync()` for each author. Each request made 101 sequential database round trips.
2. **Missing index on Author.** The only index was the clustered primary key on `Id`. For the tested author, SQL Server scanned the entire table to count just 1% of its rows. The loop repeated this query for every author.
