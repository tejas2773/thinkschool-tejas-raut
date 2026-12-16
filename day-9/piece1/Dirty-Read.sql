-- ==========================================
-- Case 1: Dirty Read
-- ==========================================

-- SESSION 1 - Step 1
USE tempdb;
GO

BEGIN TRANSACTION;

UPDATE dbo.IsolationDemo
SET Salary = 50000
WHERE Id = 1;

-- Keep transaction open.


-- SESSION 2 - Step 2
USE tempdb;
GO

SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 50000 (Uncommitted data)


-- SESSION 1 - Step 3
ROLLBACK TRANSACTION;


-- SESSION 2 - Step 4
SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 30000 (Original data)


-- ==========================================
-- Case 2: Prevent using READ COMMITTED
-- ==========================================

-- SESSION 1 - Step 1
BEGIN TRANSACTION;

UPDATE dbo.IsolationDemo
SET Salary = 50000
WHERE Id = 1;

-- Keep transaction open.


-- SESSION 2 - Step 2
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;

-- SELECT waits until Session 1 commits or rolls back.


-- SESSION 1 - Step 3
ROLLBACK TRANSACTION;


-- SESSION 2 - Step 4
-- Blocked SELECT completes.
-- Output: 30000 (Original committed data)

SELECT * FROM dbo.IsolationDemo WHERE Id = 1;
-- Output: 30000