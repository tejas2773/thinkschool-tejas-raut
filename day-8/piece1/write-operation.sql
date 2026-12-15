USE Day8IndexDB;
GO

-- Remove existing temporary tables if present
DROP TABLE IF EXISTS #WithoutIndex;
DROP TABLE IF EXISTS #WithIndex;

-- Create temporary tables
SELECT TOP 0 *
INTO #WithoutIndex
FROM dbo.QuotesIndexDemo;

SELECT TOP 0 *
INTO #WithIndex
FROM dbo.QuotesIndexDemo;

-- Create indexes
CREATE CLUSTERED INDEX IX_Id
ON #WithIndex(Id);

CREATE NONCLUSTERED INDEX IX_Author
ON #WithIndex(Author);

CREATE NONCLUSTERED INDEX IX_CreatedAt
ON #WithIndex(CreatedAt);

-- Enable statistics
SET STATISTICS IO ON;
SET STATISTICS TIME ON;

-- Test 1: Without indexes
PRINT 'WITHOUT INDEXES';

INSERT INTO #WithoutIndex
SELECT *
FROM dbo.QuotesIndexDemo
WHERE Id BETWEEN 1 AND 10000;

-- Test 2: With indexes
PRINT 'WITH INDEXES';

INSERT INTO #WithIndex
SELECT *
FROM dbo.QuotesIndexDemo
WHERE Id BETWEEN 1 AND 10000;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;