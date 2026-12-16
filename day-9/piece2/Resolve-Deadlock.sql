-- Day 9 - Piece 2
-- Resolve Deadlock using Consistent Lock Ordering

-- =====================================
-- Session A - Window 1
-- =====================================

BEGIN TRANSACTION;

UPDATE dbo.DeadlockAccounts
SET Balance = Balance - 1000
WHERE AccountId = 1;

WAITFOR DELAY '00:00:10';

UPDATE dbo.DeadlockAccounts
SET Balance = Balance + 1000
WHERE AccountId = 2;

COMMIT TRANSACTION;


-- =====================================
-- Session B - Window 2
-- =====================================

BEGIN TRANSACTION;

UPDATE dbo.DeadlockAccounts
SET Balance = Balance + 500
WHERE AccountId = 1;

WAITFOR DELAY '00:00:10';

UPDATE dbo.DeadlockAccounts
SET Balance = Balance - 500
WHERE AccountId = 2;

COMMIT TRANSACTION;

-- Verify the final balances
SELECT * FROM dbo.DeadlockAccounts;