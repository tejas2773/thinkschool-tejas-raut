USE tempdb;
GO

DROP TABLE IF EXISTS dbo.IsolationDemo;
GO

CREATE TABLE dbo.IsolationDemo
(
    Id INT PRIMARY KEY,
    Name VARCHAR(50),
    Salary INT
);

INSERT INTO dbo.IsolationDemo (Id, Name, Salary)
VALUES
(1, 'Tejas', 30000),
(2, 'Rahul', 40000);

SELECT * FROM dbo.IsolationDemo;