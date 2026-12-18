-- Day 7 Piece 1 (SQLite): each author with their active quote count and most recent quote.
-- Same logic as authors-latest-quote.sql (SQL Server): two CTEs + INNER JOIN, no correlated
-- subquery. Differences: no "dbo." schema, LIMIT 10 instead of TOP (10).
-- Target: QuotesApi/quotes.db (needs SQLite 3.25+ for ROW_NUMBER()).

WITH AuthorCounts AS (
    -- Step 1: one row per author with the number of active quotes.
    SELECT Author,
           COUNT(*) AS QuoteCount
    FROM Quotes
    WHERE IsDeleted = 0
    GROUP BY Author
),
RankedQuotes AS (
    -- Step 2: number each author's active quotes, newest first.
    -- Id DESC breaks ties when two quotes share the same CreatedAt.
    SELECT Author,
           Text,
           CreatedAt,
           ROW_NUMBER() OVER (
               PARTITION BY Author
               ORDER BY CreatedAt DESC, Id DESC
           ) AS RowNum
    FROM Quotes
    WHERE IsDeleted = 0
)
SELECT ac.Author,
       ac.QuoteCount,
       rq.Text      AS MostRecentQuote,
       rq.CreatedAt
FROM AuthorCounts AS ac
INNER JOIN RankedQuotes AS rq
        ON rq.Author = ac.Author
WHERE rq.RowNum = 1
ORDER BY ac.QuoteCount DESC,
         ac.Author ASC
LIMIT 10;
