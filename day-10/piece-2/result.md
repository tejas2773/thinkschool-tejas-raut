# Day 10 · Piece 2 — Query translation and projections

I used EF Core’s `LogTo()` to inspect the SQL sent to SQL Server. With sensitive data logging enabled in development, I could see that `@author` was `'Author_500'`.

## 1. Original query

```csharp
var author = "Author_500";
var quotes = await context.Quotes
    .Where(q => q.Author == author)
    .ToListAsync();
```

EF fetched all five mapped columns for 100 matching rows.

```sql
SELECT [q].[Id], [q].[Author], [q].[CreatedAt], [q].[IsDeleted], [q].[QuoteText]
FROM [dbo].[QuotesIndexDemo] AS [q]
WHERE [q].[Author] = @author
```

## 2. Projection with QuoteDto

**What is projection?** Projection means selecting only the columns we need to avoid fetching unnecessary data. I used `Select()` to fetch only `Author` and `QuoteText`.

```csharp
var projectedQuotes = await context.Quotes
    .Where(q => q.Author == author)
    .Select(q => new QuoteDto
    {
        Author = q.Author,
        QuoteText = q.QuoteText
    })
    .ToListAsync();
```

```sql
SELECT [q].[Author], [q].[QuoteText]
FROM [dbo].[QuotesIndexDemo] AS [q]
WHERE [q].[Author] = @author
```

The filter stayed the same. SQL Server returned 100 rows with only the two requested columns.

## 3. Client-side filtering

**What does `AsEnumerable()` do?** It makes C# handle the filtering that comes after it. Here, I placed `AsEnumerable()` before `Where()`, so when `ToList()` ran, SQL Server sent all rows to the application. C# had to check every row, which increased the workload and can increase memory usage.

```csharp
var clientQuotes = context.Quotes
    .AsEnumerable()
    .Where(q => q.Author == author)
    .ToList();
```

```sql
SELECT [q].[Id], [q].[Author], [q].[CreatedAt], [q].[IsDeleted], [q].[QuoteText]
FROM [dbo].[QuotesIndexDemo] AS [q]
```

The SQL had no `WHERE` clause. The 100 rows shown in the output were the matches left after C# filtered the data.

## 4. Fix and verification

```csharp
var serverQuotes = await context.Quotes
    .Where(q => q.Author == author)
    .ToListAsync();
```

```sql
SELECT [q].[Id], [q].[Author], [q].[CreatedAt], [q].[IsDeleted], [q].[QuoteText]
FROM [dbo].[QuotesIndexDemo] AS [q]
WHERE [q].[Author] = @author
```

Removing `AsEnumerable()` kept the filter in the EF Core query. The log showed `@author='Author_500'` and the SQL contained the filter. SQL Server returned only the 100 matching rows.
