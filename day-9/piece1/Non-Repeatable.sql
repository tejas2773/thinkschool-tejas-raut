-- ==========================================
-- Case 1: Non-Repeatable Read
-- ==========================================

-- SESSION 1 - Step 1
USE tempdb;
GO

SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

BEGIN TRANSACTION;

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 30000


-- SESSION 2 - Step 2
USE tempdb;
GO

BEGIN TRANSACTION;

UPDATE dbo.IsolationDemo
SET Salary = 50000
WHERE Id = 1;

COMMIT TRANSACTION;


-- SESSION 1 - Step 3
SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 50000

COMMIT TRANSACTION;


-- Reset data
UPDATE dbo.IsolationDemo
SET Salary = 30000
WHERE Id = 1;


-- ==========================================
-- Case 2: Prevent using REPEATABLE READ
-- ==========================================

-- SESSION 1 - Step 1
SET TRANSACTION ISOLATION LEVEL REPEATABLE READ;

BEGIN TRANSACTION;

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 30000


-- SESSION 2 - Step 2
BEGIN TRANSACTION;

UPDATE dbo.IsolationDemo
SET Salary = 50000
WHERE Id = 1;

COMMIT TRANSACTION;

-- UPDATE waits until Session 1 commits.


-- SESSION 1 - Step 3
SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 30000

COMMIT TRANSACTION;

-- SESSION 2 - Step 4
-- After Session 1 commits, the blocked UPDATE completes.

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 50000
