/*
  Day 11 Piece 1 - Performance seed data for QuotesPerf.dbo.Quotes

  Target: 50,000 quotes = 100 authors x 500 quotes.
    Quote n (1..50000) -> Author_((n - 1) / 500 + 1), Text 'Performance test quote n'
    Quotes 1 and 2 already exist (created through the API) and are left untouched,
    so this script inserts quote numbers 3..50000.

  Safe to rerun: a quote is inserted only if its Text does not exist yet.
  Everything runs in one transaction; any failed check rolls it back.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @start   datetime2 = SYSUTCDATETIME();
DECLARE @now     datetime2 = SYSUTCDATETIME();   -- one reference point for all timestamps
DECLARE @inserted int;

-- 1. Guard: correct database, and the API-created quote 1 exists with an OwnerKey.
IF DB_NAME() <> N'QuotesPerf'
    THROW 50001, 'Wrong database: this script must run against QuotesPerf.', 1;

DECLARE @ownerKey nvarchar(max) = (SELECT OwnerKey FROM dbo.Quotes WHERE Id = 1);
IF @ownerKey IS NULL
    THROW 50002, 'Quote Id 1 (with OwnerKey) not found; create it through the API first.', 1;

-- Snapshot of the two API-created rows, to prove later that they did not change.
DECLARE @existingBefore int =
    (SELECT CHECKSUM_AGG(CHECKSUM(Id, OwnerKey, Author, Text, IsDeleted, CreatedAt))
     FROM dbo.Quotes WHERE Id IN (1, 2));

BEGIN TRY
    BEGIN TRANSACTION;

    -- 2. Set-based insert: generate numbers 1..100000 from a digits table, keep 3..50000.
    WITH Digits AS (
        SELECT d FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS v(d)
    ),
    Numbers AS (
        SELECT ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
        FROM Digits a CROSS JOIN Digits b CROSS JOIN Digits c
             CROSS JOIN Digits d CROSS JOIN Digits e          -- 10^5 rows
    ),
    NewQuotes AS (
        SELECT
            n,
            CONCAT(N'Author_', (n - 1) / 500 + 1)         AS Author,
            CONCAT(N'Performance test quote ', n)          AS Text,
            -- Older quote numbers are older: one minute apart, plus 0-59 s of jitter.
            -- Quote 50000 is ~1 minute before @now, quote 3 is ~35 days ago. Never in the future.
            DATEADD(SECOND, -((n * 7919) % 60),
                DATEADD(MINUTE, -(50001 - n), @now))       AS CreatedAt
        FROM Numbers
        WHERE n BETWEEN 3 AND 50000
    )
    INSERT INTO dbo.Quotes (OwnerKey, Author, Text, IsDeleted, CreatedAt)
    SELECT @ownerKey, q.Author, q.Text, 0, q.CreatedAt
    FROM NewQuotes q
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Quotes x WHERE x.Text = q.Text)
    ORDER BY q.n;                                          -- Ids follow quote numbers

    SET @inserted = @@ROWCOUNT;

    -- 3. Validate the whole table before committing.
    IF (SELECT COUNT(*) FROM dbo.Quotes) <> 50000
        THROW 50010, 'Validation failed: total row count is not 50,000.', 1;

    IF (SELECT COUNT(DISTINCT Author) FROM dbo.Quotes) <> 100
        THROW 50011, 'Validation failed: distinct author count is not 100.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes GROUP BY Author HAVING COUNT(*) <> 500)
        THROW 50012, 'Validation failed: some author does not have exactly 500 quotes.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes GROUP BY Text HAVING COUNT(*) > 1)
        THROW 50013, 'Validation failed: duplicate quote texts found.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes
               WHERE CreatedAt IS NULL OR CreatedAt <= '2000-01-01' OR CreatedAt > SYSUTCDATETIME())
        THROW 50014, 'Validation failed: default, NULL or future CreatedAt values found.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes WHERE OwnerKey IS NULL OR OwnerKey <> @ownerKey)
        THROW 50015, 'Validation failed: missing or inconsistent OwnerKey values.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes WHERE IsDeleted <> 0)
        THROW 50016, 'Validation failed: soft-deleted rows found.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Quotes WHERE LEN(Author) > 200 OR LEN(Text) > 1000)
        THROW 50017, 'Validation failed: Author/Text exceeds entity length limits.', 1;

    IF @existingBefore <> (SELECT CHECKSUM_AGG(CHECKSUM(Id, OwnerKey, Author, Text, IsDeleted, CreatedAt))
                           FROM dbo.Quotes WHERE Id IN (1, 2))
        THROW 50018, 'Validation failed: existing API-created rows changed.', 1;

    COMMIT TRANSACTION;

    PRINT CONCAT('Seed committed. Rows inserted this run: ', @inserted,
                 '. Elapsed: ', DATEDIFF(MILLISECOND, @start, SYSUTCDATETIME()), ' ms.');
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    PRINT 'Seed rolled back.';
    THROW;
END CATCH;
