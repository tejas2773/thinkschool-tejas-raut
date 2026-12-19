# Day 12 · Piece 2 — When to reach for Dapper

I reimplemented the optimized author-count query from `GET /api/quotes/slow` using Dapper. Both versions return a dictionary of active quote counts by author.

## 1. EF Core implementation

```csharp
private static Task<Dictionary<string, int>> CountQuotesByAuthorWithEfAsync(
    QuotesDbContext db, CancellationToken cancellationToken)
{
    return db.Quotes
        .GroupBy(quote => quote.Author)
        .Select(group => new { Author = group.Key, Count = group.Count() })
        .ToDictionaryAsync(
            item => item.Author, item => item.Count, cancellationToken);
}
```

### SQL captured from the EF Core command log

```sql
SELECT [q].[Author], COUNT(*) AS [Count]
FROM [Quotes] AS [q]
WHERE [q].[IsDeleted] = CAST(0 AS bit)
GROUP BY [q].[Author]
```

## 2. Dapper implementation and handwritten SQL

```csharp
private const string QuoteCountsByAuthorSql = """
    SELECT [Author], COUNT(*) AS [Count]
    FROM [Quotes]
    WHERE [IsDeleted] = CAST(0 AS bit)
    GROUP BY [Author];
    """;

private static async Task<Dictionary<string, int>> CountQuotesByAuthorWithDapperAsync(
    QuotesDbContext db, CancellationToken cancellationToken)
{
    var connection = db.Database.GetDbConnection();
    var rows = await connection.QueryAsync<(string Author, int Count)>(
        new CommandDefinition(QuoteCountsByAuthorSql,
            cancellationToken: cancellationToken));

    return rows.ToDictionary(row => row.Author, row => row.Count);
}
```

Both queries filter out deleted quotes, group by author and count each group. EF Core adds the soft-delete condition through its global query filter. I included the same condition explicitly in the Dapper SQL.

## 3. Timing comparison

I called `GET /api/quotes/slow/compare` three times against the same SQL Server database, `QuotesPerf`. Each run included 5 warm-ups and 50 measured calls per implementation, alternating which ran first. `Stopwatch` measured each call through dictionary creation. Result checks and HTTP response serialization were outside the timer.

| Run | EF Core mean (ms) | Dapper mean (ms) |
|---|---:|---:|
| 1 | 16.079 | 15.922 |
| 2 | 12.090 | 12.317 |
| 3 | 13.172 | 12.477 |
| **Overall mean · 150 calls each** | **13.780** | **13.572** |

All 150 pairs returned identical counts for 50,000 active quotes across 100 authors. Dapper averaged **0.208 ms (1.51%) less per call**. EF Core had the lower mean in run 2.

## 4. My rule for Dapper vs EF Core

Use EF Core by default. For a frequently used read query, optimize the query and indexes first, then compare both implementations with the same data and verify that their results match. Choose Dapper when repeated measurements show a consistent improvement large enough to justify maintaining the SQL and filters by hand. I would keep EF Core for this endpoint because the average saving was only 0.208 ms per call and Dapper was slower in one of the three runs.
