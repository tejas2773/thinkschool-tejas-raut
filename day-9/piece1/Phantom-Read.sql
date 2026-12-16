-- ==========================================
-- Case 1: Phantom Read
-- ==========================================

-- SESSION 1 - Step 1
USE tempdb;
GO

SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;

BEGIN TRANSACTION;

SELECT * FROM dbo.IsolationDemo
WHERE Id >= 1;

-- Output: 2 rows
-- Keep transaction open.


-- SESSION 2 - Step 2
USE tempdb;
GO

BEGIN TRANSACTION;

INSERT INTO dbo.IsolationDemo (Id, Name, Salary)
VALUES (3, 'Amit', 50000);

COMMIT TRANSACTION;


-- SESSION 1 - Step 3
SELECT * FROM dbo.IsolationDemo
WHERE Id >= 1;

-- Output: 3 rows (Phantom row appears)

COMMIT TRANSACTION;


-- Reset data
DELETE FROM dbo.IsolationDemo WHERE Id = 3;


-- ==========================================
-- Case 2: Prevent using SERIALIZABLE
-- ==========================================

-- SESSION 1 - Step 1
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

BEGIN TRANSACTION;

SELECT * FROM dbo.IsolationDemo
WHERE Id >= 1;

-- Output: 2 rows
-- Keep transaction open.


-- SESSION 2 - Step 2
BEGIN TRANSACTION;

INSERT INTO dbo.IsolationDemo (Id, Name, Salary)
VALUES (3, 'Amit', 50000);

COMMIT TRANSACTION;

-- INSERT waits until Session 1 commits.


-- SESSION 1 - Step 3
SELECT * FROM dbo.IsolationDemo
WHERE Id >= 1;

-- Output: 2 rows (No phantom row)

COMMIT TRANSACTION;


-- SESSION 2 - Step 4
-- After Session 1 commits, the blocked INSERT completes.

SELECT * FROM dbo.IsolationDemo
WHERE Id >= 1;

-- Output: 3 rows