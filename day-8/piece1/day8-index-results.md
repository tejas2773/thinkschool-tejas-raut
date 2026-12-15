# Day 8 · Clustered vs. non-clustered indexes

I tested each query on 100,000 rows in `Day8IndexDB.dbo.QuotesIndexDemo` before and after creating its index. I used `SET STATISTICS IO ON` to measure logical reads and checked the actual execution plans.

## Logical reads

| Index | Before | After |
|---|---:|---:|
| Clustered on `Id` | 1,405 | 3 |
| Non-clustered on `Author` | 1,456 | 4 |
| Non-clustered on `CreatedAt` | 1,456 | 6 |

## 1. Clustered index on Id

```sql
CREATE CLUSTERED INDEX IX_QuotesIndexDemo_Id
ON dbo.QuotesIndexDemo(Id);

SELECT *
FROM dbo.QuotesIndexDemo
WHERE Id = 50000;
```

**Execution plan** — Table Scan → Clustered Index Seek

## 2. Non-clustered index on Author

```sql
CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_Author
ON dbo.QuotesIndexDemo(Author);

SELECT Id, Author
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';
```

**Execution plan** — Clustered Index Scan → Index Seek

## 3. Non-clustered index on CreatedAt

```sql
CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_CreatedAt
ON dbo.QuotesIndexDemo(CreatedAt);

SELECT Id, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE CreatedAt >= '2025-02-01'
  AND CreatedAt < '2025-02-02';
```

**Execution plan after indexing** — Index Seek

## Write-side cost observation

Inserting the same 10,000 rows took 27 ms without indexes and 249 ms with three indexes, illustrating the extra work SQL Server did to maintain the indexes during insertion.
