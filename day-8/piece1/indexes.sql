--create table without index 

CREATE TABLE dbo.QuotesIndexDemo
(
    Id INT NOT NULL,
    Author NVARCHAR(100) NOT NULL,
    QuoteText NVARCHAR(500) NOT NULL,
    CreatedAt DATETIME2 NOT NULL,
    IsDeleted BIT NOT NULL
);
GO

--Generate 100,000 dummy records

WITH Numbers AS
(
    SELECT TOP (100000)
        ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a
    CROSS JOIN sys.all_objects b
)
INSERT INTO dbo.QuotesIndexDemo
    (Id, Author, QuoteText, CreatedAt, IsDeleted)
SELECT
    n,
    CONCAT('Author_', n % 1000),
    CONCAT('This is sample quote number ', n),
    DATEADD(MINUTE, n, CAST('2025-01-01' AS DATETIME2)),
    0
FROM Numbers;
GO


--Measure performance before clustered indexes

SET STATISTICS IO ON;
SET STATISTICS PROFILE ON;
GO

SELECT * FROM dbo.QuotesIndexDemo WHERE Id = 50000;
GO

--Create the clustered index

CREATE CLUSTERED INDEX IX_QuotesIndexDemo_Id ON dbo.QuotesIndexDemo(Id);
GO

--Measure performance after clustered indexing

SET STATISTICS IO ON;

SELECT *
FROM dbo.QuotesIndexDemo
WHERE Id = 50000;

--Measure performance before creating the non-clustered index on Author.

SET STATISTICS IO ON;

SELECT Id, Author
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';

--Create the non-clustered index on Author

CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_Author
ON dbo.QuotesIndexDemo(Author);

--Measure performance after creating the non-clustered index on Author.

SET STATISTICS IO ON;

SELECT Id, Author
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';

--Measure performance before creating the non-clustered index on CreatedAt

SET STATISTICS IO ON;

SELECT Id, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE CreatedAt >= '2025-02-01'
  AND CreatedAt < '2025-02-02';

--Create the non-clustered index on CreatedAt

CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_CreatedAt
ON dbo.QuotesIndexDemo(CreatedAt);

--Measure performance after creating the non-clustered index on CreatedAt

SET STATISTICS IO ON;

SELECT Id, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE CreatedAt >= '2025-02-01'
  AND CreatedAt < '2025-02-02';
