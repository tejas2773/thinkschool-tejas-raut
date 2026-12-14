-- Day 7 | Piece 3 | Set operations in SQLite
-- Run against the database created with piece3_seed.sql.

-- 1. Which authors have quotes but no tags?
-- EXCEPT starts with all authors and removes anyone with at least one tagged quote.
SELECT Author FROM Quotes
EXCEPT
SELECT q.Author
FROM Quotes AS q
JOIN Tags AS t ON t.QuoteId = q.Id
ORDER BY Author;


-- 2. Which authors appear in both the classic and modern sets?
-- INTERSECT keeps authors who appear in both lists, even on different quotes.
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



-- 3. Which distinct tags appear across classic and modern?
-- UNION combines both lists and removes duplicates, so Science appears once.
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

