# Day 8 · Piece 2 — Covering indexes and included columns

## Why We Used INCLUDE

The existing non-clustered index on Author contained Author
and the clustered index key Id.

However, our query also required QuoteText and CreatedAt.
Since these columns were missing from the Author index,
SQL Server performed 100 Key Lookups to retrieve them.

We added QuoteText and CreatedAt using INCLUDE because
these columns were required only for the SELECT output.

### Column Selection

| Column | Purpose |
|---|---|
| Author | Index key used for filtering in the WHERE clause |
| Id | Automatically available as the clustered index key |
| QuoteText | Included to retrieve data without a Key Lookup |
| CreatedAt | Included to retrieve data without a Key Lookup |

## 1. Before execution plan

```sql
SET STATISTICS IO ON;

SELECT Id, Author, QuoteText, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';
```

The Index Seek found 100 rows in the existing Author index. Nested Loops triggered a Key Lookup for each row to fetch `QuoteText` and `CreatedAt`. The Key Lookup accounted for 99% of the estimated query cost.

![Before — Index Seek and Key Lookup feeding Nested Loops](before-covering-index.png)

## 2. Covering index with INCLUDE

```sql
CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_Author_Covering
ON dbo.QuotesIndexDemo(Author)
INCLUDE (QuoteText, CreatedAt);
```

I kept `Author` as the search key and included the two missing columns. SQL Server already stores `Id` in this nonclustered index because it is the clustered index key.

## 3. After execution plan

I ran the same SELECT query again. A single Index Seek returned all four columns for 100 rows. The Key Lookup and Nested Loops operators disappeared.

![After — a single Index Seek returns 100 rows](after-covering-index.png)

## 4. Logical reads delta

| Metric | Before | After |
|---|---:|---:|
| Logical reads | 319 | 6 |
| Key Lookup executions | 100 | 0 |
| Physical reads | 0 | 0 |
| Rows returned | 100 | 100 |
| Query elapsed time in the captured plan | 28 ms | 3 ms |

**Delta (after − before)** = 6 − 319 = **−313 logical reads**

**Percentage reduction** = (313 / 319) × 100 = **98.12%**


