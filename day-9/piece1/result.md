# Day 9 - Piece 1: Transaction Isolation Levels

## Objective

Demonstrate three concurrency anomalies using two SQL Server
sessions and identify the lowest isolation level that prevents each.

## Results

| Anomaly | Lowest Isolation Level That Prevents It |
|---|---|
| Dirty Read | READ COMMITTED |
| Non-Repeatable Read | REPEATABLE READ |
| Phantom Read | SERIALIZABLE |

## Observations

### 1. Dirty Read
Session 2 reads an uncommitted salary of 50000, which is later
rolled back to 30000. READ COMMITTED prevents this.

### 2. Non-Repeatable Read
Session 1 reads the same salary twice within a transaction and
gets different values (30000 and 50000). REPEATABLE READ
prevents this by holding shared locks until the transaction ends.

### 3. Phantom Read
Session 1 executes the same query twice and receives different
row counts (2 and 3). SERIALIZABLE prevents it from by not allowing inserting new record .

## Conclusion

Higher isolation levels provide stronger data consistency but
can increase blocking and reduce concurrency.