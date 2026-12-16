-- Session A

BEGIN TRANSACTION;

UPDATE dbo.DeadlockAccounts
SET Balance = Balance - 1000
WHERE AccountId = 1;

WAITFOR DELAY '00:00:10';

UPDATE dbo.DeadlockAccounts
SET Balance = Balance + 1000
WHERE AccountId = 2;

COMMIT TRANSACTION;


-- Session B
-- Execute in a separate query window within 10 seconds of Session A.

BEGIN TRANSACTION;

UPDATE dbo.DeadlockAccounts
SET Balance = Balance - 500
WHERE AccountId = 2;

WAITFOR DELAY '00:00:10';

UPDATE dbo.DeadlockAccounts
SET Balance = Balance + 500
WHERE AccountId = 1;

COMMIT TRANSACTION;