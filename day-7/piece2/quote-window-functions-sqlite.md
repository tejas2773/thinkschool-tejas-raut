# Day 7 · Piece 2 — Running quote counts and gaps by author

For each active quote, show how many quotes the author has written so far and how many calendar days have passed since their previous quote.

## SQLite query

```sql
SELECT Id, Author, Text, CreatedAt,
       COUNT(*) OVER (
           PARTITION BY Author
           ORDER BY CreatedAt, Id
       ) AS RunningCount,
       CAST(
           JULIANDAY(DATE(CreatedAt)) -
           JULIANDAY(DATE(
               LAG(CreatedAt) OVER (
                   PARTITION BY Author
                   ORDER BY CreatedAt, Id
               )
           ))
           AS INTEGER
       ) AS GapInDays
FROM Quotes
WHERE IsDeleted = 0
ORDER BY Author, CreatedAt, Id;
```

## DB Browser for SQLite output

The query returned **46 active quotes from 18 authors**. Blank gap cells from DB Browser appear as `NULL` below.

|  Id | Author       | Text                                                         | CreatedAt           | RunningCount | GapInDays |
| --: | ------------ | ------------------------------------------------------------ | ------------------- | -----------: | --------: |
|  17 | Ada Lane     | Small steps every day add up to big journeys.                | 2026-01-05 09:00:00 |            1 |      NULL |
|  18 | Ada Lane     | Curiosity is the engine of learning.                         | 2026-02-10 10:15:00 |            2 |        36 |
|  19 | Ada Lane     | Write code for the next person who reads it.                 | 2026-03-18 14:30:00 |            3 |        36 |
|  20 | Ada Lane     | Done is better than perfect, but tested is better than done. | 2026-05-02 08:45:00 |            4 |        45 |
|  21 | Ada Lane     | Ask the second question, not just the first.                 | 2026-07-21 16:00:00 |            5 |        80 |
|  23 | Ben Okafor   | Patience turns problems into progress.                       | 2026-01-20 11:00:00 |            1 |      NULL |
|  24 | Ben Okafor   | A clear plan beats a clever plan.                            | 2026-04-12 13:20:00 |            2 |        82 |
|  25 | Ben Okafor   | Tie test A: same timestamp, inserted first (lower Id).       | 2026-11-20 09:00:00 |            3 |       222 |
|  26 | Ben Okafor   | Tie test B: same timestamp, inserted second (higher Id).     | 2026-11-20 09:00:00 |            4 |         0 |
|   4 | Blake        | Just do It.                                                  | 0001-01-01 00:00:00 |            1 |      NULL |
|  27 | Chen Wei     | Good questions open more doors than good answers.            | 2026-02-01 07:30:00 |            1 |      NULL |
|  28 | Chen Wei     | Simplicity is a feature.                                     | 2026-03-03 09:45:00 |            2 |        30 |
|  29 | Chen Wei     | Measure twice, deploy once.                                  | 2026-06-14 18:10:00 |            3 |       103 |
|  30 | Chen Wei     | Every bug is a lesson in disguise.                           | 2026-10-05 10:00:00 |            4 |       113 |
|  31 | Dana Ruiz    | Teams win when everyone can see the scoreboard.              | 2026-01-11 08:00:00 |            1 |      NULL |
|  32 | Dana Ruiz    | Feedback is a gift, even when it is wrapped badly.           | 2026-04-22 12:30:00 |            2 |       101 |
|  33 | Dana Ruiz    | Logs tell the story your code forgot to mention.             | 2026-08-08 14:00:00 |            3 |       108 |
|  34 | Dana Ruiz    | Name things for what they do, not how they do it.            | 2026-09-30 15:00:00 |            4 |        53 |
|  36 | Eli Brooks   | Rest is part of the work.                                    | 2026-02-14 07:00:00 |            1 |      NULL |
|  37 | Eli Brooks   | Read the error message twice before searching.               | 2026-05-19 10:40:00 |            2 |        94 |
|  38 | Eli Brooks   | The best time to write a test is before the bug.             | 2026-08-27 11:30:00 |            3 |       100 |
|  39 | Farah Khan   | Consistency beats intensity.                                 | 2026-03-09 09:00:00 |            1 |      NULL |
|  40 | Farah Khan   | Clarity is kindness in writing.                              | 2026-06-01 13:15:00 |            2 |        84 |
|  41 | Farah Khan   | Start with why, then show how.                               | 2026-11-11 08:00:00 |            3 |       163 |
|  42 | Gus Moreno   | Slow is smooth, and smooth is fast.                          | 2026-01-28 16:20:00 |            1 |      NULL |
|  43 | Gus Moreno   | Leave the campsite cleaner than you found it.                | 2026-04-04 11:11:00 |            2 |        66 |
|  44 | Gus Moreno   | Automate the boring parts first.                             | 2026-07-07 19:45:00 |            3 |        94 |
|  45 | Hana Sato    | A good default saves a thousand decisions.                   | 2026-03-25 08:30:00 |            1 |      NULL |
|  46 | Hana Sato    | Small pull requests get better reviews.                      | 2026-10-18 06:15:00 |            2 |       207 |
|  47 | Ivan Petrov  | Data beats opinions, but context beats data.                 | 2026-02-22 12:00:00 |            1 |      NULL |
|  48 | Ivan Petrov  | Indexes are promises you make to your queries.               | 2026-09-09 09:09:00 |            2 |       199 |
|  49 | Jo Mensah    | Kind words cost nothing and build everything.                | 2026-05-05 15:30:00 |            1 |      NULL |
|  50 | Jo Mensah    | Learn the rule before you break it.                          | 2026-12-02 17:30:00 |            2 |       211 |
|  51 | Kai Nolan    | Focus is saying no to good ideas.                            | 2026-06-06 12:00:00 |            1 |      NULL |
|  54 | Lena Fischer | Write it down, or it did not happen.                         | 2026-04-30 10:30:00 |            1 |      NULL |
|   3 | Tejas        | Keep learning.                                               | 0001-01-01 00:00:00 |            1 |      NULL |
|   9 | Tejas        | Small steps every day lead to big changes.                   | 0001-01-01 00:00:00 |            2 |         0 |
|  13 | Tejas Raut   | Small steps lead to big results.                             | 0001-01-01 00:00:00 |            1 |      NULL |
|  14 | Tejas Raut   | hiiii                                                        | 0001-01-01 00:00:00 |            2 |         0 |
|  15 | Tejas Raut   | Small steps lead to big results.                             | 0001-01-01 00:00:00 |            3 |         0 |
|  16 | Tejas Raut   | Small steps lead to big results.                             | 0001-01-01 00:00:00 |            4 |         0 |
|   8 | Test         | Limit test quote 1                                           | 0001-01-01 00:00:00 |            1 |      NULL |
|  10 | Test Author  | Testing JWT authentication.                                  | 0001-01-01 00:00:00 |            1 |      NULL |
|  11 | Test Author  | Testing JWT authentication.                                  | 0001-01-01 00:00:00 |            2 |         0 |
|  12 | Test Author  | Testing JWT authentication.                                  | 0001-01-01 00:00:00 |            3 |         0 |
|   6 | franklin     | Play as much as you can                                      | 0001-01-01 00:00:00 |            1 |      NULL |

## Reading the results

- **Running count** — Ada Lane’s count goes from 1 to 5. It restarts at 1 for Ben Okafor because both windows use `PARTITION BY Author`.
- **First quote** — Each author’s first gap is `NULL` because `LAG()` has no previous row.
- **Calendar days** — Ada’s second quote came 36 calendar days after her first. `DATE()` removes the time before the query subtracts the two Julian day values.
- **Identical timestamps** — Ben’s quotes 25 and 26 share a timestamp. Ordering by `Id` breaks the tie, so their counts are 3 and 4. Quote 26 has a gap of 0 days.
- **Data limitation** — 12 rows use the default timestamp `0001-01-01 00:00:00`. The query counts these rows. A zero gap between two default timestamps cannot confirm that the quotes were written on the same day.
