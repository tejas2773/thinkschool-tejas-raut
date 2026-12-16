-- Day 9 - Piece 2
-- Deadlock demonstration setup

CREATE TABLE dbo.DeadlockAccounts
(
    AccountId INT PRIMARY KEY,
    AccountName VARCHAR(50) NOT NULL,
    Balance DECIMAL(10,2) NOT NULL
);

INSERT INTO dbo.DeadlockAccounts
    (AccountId, AccountName, Balance)
VALUES
    (1, 'Tejas', 10000),
    (2, 'Rahul', 20000);

SELECT * FROM dbo.DeadlockAccounts;


