# Day 9 – Piece 2 – Reproduce and resolve a deadlock

SQL Server chose Session B (SPID 65) as the deadlock victim. After I changed the order of its two updates, both transfers completed and the total balance stayed at 30,000.00.

## Reproduction

I ran [setup.sql](setup.sql) in `tempdb` and opened two separate SQL Server sessions. I started Session A from [Reproduce-Deadlock.sql](Reproduce-Deadlock.sql), then started Session B in the second window during A’s 10-second delay.

| Session | First update | Second update | Outcome |
| --- | --- | --- | --- |
| A (SPID 59) | Subtract 1,000 from Account 1 | Add 1,000 to Account 2 | Committed |
| B (SPID 65) | Subtract 500 from Account 2 | Add 500 to Account 1 | Rolled back |

### Victim message from Session B

```text
Msg 1205, Level 13, State 51, Line 11
Transaction (Process ID 65) was deadlocked on lock resources with another process and has been chosen as the deadlock victim. Rerun the transaction.
```

## Deadlock graph

I used [Capture-Deadlock.sql](Capture-Deadlock.sql) to retrieve the [original deadlock XML](deadlock-graph.xdl) from the SQL Server `system_health` Extended Events session.

![Session A held Account 1 and requested Account 2. Session B held Account 2 and requested Account 1.](deadlock-graph.png)

*Diagram reconstructed from the captured XML.*

The graph showed two exclusive (X) locks on primary keys in `tempdb.dbo.DeadlockAccounts`. Each session held the key the other needed. Rolling back Session B released its lock on Account 2, allowing Session A to finish.

## Fix

In [Resolve-Deadlock.sql](Resolve-Deadlock.sql), I left Session A unchanged and reversed the order of Session B’s updates. Session B now adds 500 to Account 1 first, then subtracts 500 from Account 2. I kept the 10-second delay in both sessions for testing.

**Why it works** — Both transactions lock Account 1 first, so the waiting transaction cannot hold Account 2 and block the first transaction from finishing.

## Verification

I ran both sessions again and checked the balances after the transfers.

```sql
SELECT AccountId, AccountName, Balance
FROM dbo.DeadlockAccounts
ORDER BY AccountId;
```

| Account ID | Account name | Final balance |
| --- | --- | ---: |
| 1 | Tejas | 8,500.00 |
| 2 | Rahul | 21,500.00 |
| | **Total** | **30,000.00** |

The fixed run started from the balances left by the reproduction. Session A had already transferred 1,000 once. The fixed run transferred another 1,000 to Rahul and 500 back to Tejas, with no Error 1205.
