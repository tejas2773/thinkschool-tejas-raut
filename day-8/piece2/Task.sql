-- Before creating covering index

SET STATISTICS IO ON;
SET STATISTICS PROFILE ON;

SELECT Id, Author, QuoteText, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';


-- Create covering index

CREATE NONCLUSTERED INDEX IX_QuotesIndexDemo_Author_Covering
ON dbo.QuotesIndexDemo(Author)
INCLUDE (QuoteText, CreatedAt);

-- After creating covering index

-- After creating covering index

SET STATISTICS IO ON;

SELECT Id, Author, QuoteText, CreatedAt
FROM dbo.QuotesIndexDemo
WHERE Author = 'Author_500';
