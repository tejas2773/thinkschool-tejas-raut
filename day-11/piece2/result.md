# Day 11 · Piece 2 — Reducing p99 for GET /api/quotes/slow

**p99 fell from 21.51 s to 350.9 ms.** The measured improvement was **61.3×** (21,510 ÷ 350.9), exceeding the 10× target of 2,151 ms or less.

## Load test results

I ran `k6 run .\load-test.js` against the same endpoint with 10 virtual users for 60 seconds in both runs. The SQL Server database `QuotesPerf` contained 50,000 active quotes across 100 authors, with 500 quotes per author.

| k6 metric | Before | After |
|---|---:|---:|
| Median HTTP duration (p50) | 19.61 s | 173.01 ms |
| HTTP duration (p99) | 21.51 s | 350.9 ms |
| Completed requests | 34 | 3,136 |
| HTTP 200 responses | 34 | 3,136 |
| Failed requests | 0 | 0 |

Only 34 requests completed in the baseline run, so the original p99 is a rough estimate. The k6 check verified HTTP 200 status. It did not compare response bodies.

## What changed by file

### 1. `QuoteEndpoints.cs`

In `GetQuoteCountsSlowAsync`, I replaced the distinct-author query and the loop that awaited one `CountAsync()` per author. With 100 authors, the old code made 101 database calls per request.

The new query groups and counts quotes in SQL Server. EF Core retrieves one row per author in one query, then builds the same author-to-count dictionary. The route and cancellation token handling stayed unchanged.

```csharp
var counts = await db.Quotes
    .GroupBy(quote => quote.Author)
    .Select(group => new
    {
        Author = group.Key,
        Count = group.Count()
    })
    .ToDictionaryAsync(
        item => item.Author,
        item => item.Count,
        cancellationToken);

return Results.Ok(counts);
```

### 2. `QuotesDbContext.cs`

I kept the soft-delete filter and limited `Author` to 200 characters so SQL Server could use it as an index key. The composite index covers the filter and grouping columns. Within the active rows, the index orders entries by author, allowing SQL Server to count each group without a separate sort.

```csharp
modelBuilder.Entity<Quote>(entity =>
{
    entity.HasQueryFilter(q => !q.IsDeleted);

    entity.Property(q => q.Author)
        .HasMaxLength(200);

    entity.HasIndex(q => new { q.IsDeleted, q.Author })
        .HasDatabaseName("IX_Quotes_IsDeleted_Author");
});
```

### 3. `AddQuoteAuthorIndex migration`

I generated and applied the migration to `QuotesPerf`. It changed `Author` from `nvarchar(max)` to `nvarchar(200)` and created the nonclustered index `IX_Quotes_IsDeleted_Author`. EF Core also generated the migration designer and updated `QuotesDbContextModelSnapshot.cs`. I verified the new column length, index key order and total of 50,000 rows after migration.

## Actual execution plans

The before plan covers **one author's count** out of the 100 separate count queries. The after plan covers **all 100 authors**. The SQL timings below are for those individual statements. The k6 results above measure end-to-end HTTP requests.

| Observation | Before | After |
|---|---|---|
| Access operator | Clustered Index Scan | Index Seek |
| Index | `PK_Quotes` | `IX_Quotes_IsDeleted_Author` |
| Rows accessed | 50,000 | 50,000 |
| Rows entering Stream Aggregate | 500 after filtering | 50,000 in author order |
| Output | 1 count | 100 author counts |
| Logical reads (STATISTICS IO) | 877 | 206 |
| Physical reads | 0 | 0 |
| Elapsed time shown in the plan | 89 ms | 24 ms |

### Before — one count per author

```sql
SELECT COUNT(*)
FROM dbo.Quotes AS q
WHERE q.IsDeleted = CAST(0 AS bit)
  AND q.Author = @author;
```

**Plan:** Clustered Index Scan → Filter → Stream Aggregate → Compute Scalar → SELECT

### After — one grouped query

```sql
SELECT q.Author, COUNT(*) AS [Count]
FROM dbo.Quotes AS q
WHERE q.IsDeleted = CAST(0 AS bit)
GROUP BY q.Author;
```

**Plan:** Index Seek → Stream Aggregate → Compute Scalar → SELECT

The seek still read all 50,000 active rows. The improvement came from counting all authors in one pass through the covering index and eliminating repeated database calls. The plan shows no separate Filter, Sort or Key Lookup. A separate STATISTICS TIME run recorded 15 ms of SQL elapsed time.
