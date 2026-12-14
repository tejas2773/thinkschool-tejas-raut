# Day 7 · Piece 3 — SQL set operations

SQLite results from `query.sql` using the `Quotes`, `Tags` and `Sets` tables populated by `piece3_seed.sql`.

## 1. Authors with quotes but no tags

```sql
SELECT Author FROM Quotes
EXCEPT
SELECT q.Author
FROM Quotes AS q
JOIN Tags AS t ON t.QuoteId = q.Id
ORDER BY Author;
```

**Output**

| Author |
| --- |
| Newton |

`EXCEPT` removes every author who has at least one tagged quote. Newton is the only author left.

## 2. Authors in both classic and modern

```sql
SELECT q.Author
FROM Quotes AS q
JOIN Sets AS s ON s.QuoteId = q.Id
WHERE s.SetName = 'classic'
INTERSECT
SELECT q.Author
FROM Quotes AS q
JOIN Sets AS s ON s.QuoteId = q.Id
WHERE s.SetName = 'modern'
ORDER BY Author;
```

**Output**

| Author |
| --- |
| Einstein |

`INTERSECT` keeps authors who appear in both sets. Einstein’s quote 1 is in classic and quote 2 is in modern.

## 3. Distinct tags across classic and modern

```sql
SELECT t.TagName
FROM Tags AS t
JOIN Sets AS s ON s.QuoteId = t.QuoteId
WHERE s.SetName = 'classic'
UNION
SELECT t.TagName
FROM Tags AS t
JOIN Sets AS s ON s.QuoteId = t.QuoteId
WHERE s.SetName = 'modern'
ORDER BY TagName;
```

**Output**

| TagName |
| --- |
| Innovation |
| Knowledge |
| Motivation |
| Science |

`UNION` combines the two tag lists and removes duplicates. Science appears in both sets, so it appears once in the output.
