-- Day 7 Piece 1: SQLite version of seed-data.sql (same 38 rows).
-- Target: QuotesApi/quotes.db, table "Quotes".
-- Requires the OwnerKey (TEXT NULL) and CreatedAt (TEXT NOT NULL) columns.
--
-- 38 rows, 12 authors (fictional sample names), 34 active + 4 soft-deleted.
-- Built-in test cases:
--   * Ada Lane   : her newest row is soft-deleted, so it must NOT be returned.
--   * Ben Okafor : two active rows share the same latest CreatedAt; the higher Id must win.
--   * Kai Nolan  : 2 of his 3 rows are soft-deleted, so his active count is 1, not 3.
--
-- CreatedAt uses EF Core's SQLite text format 'yyyy-MM-dd HH:mm:ss' (UTC), which sorts
-- correctly as text.
-- Safe to rerun: a row is inserted only if the same Author + Text does not already exist.
-- Nothing is updated or deleted. Id comes from AUTOINCREMENT; OwnerKey stays NULL.

BEGIN TRANSACTION;

WITH s (SortOrder, Author, Text, IsDeleted, CreatedAt) AS (
    VALUES
    ( 1, 'Ada Lane',      'Small steps every day add up to big journeys.',                0, '2026-01-05 09:00:00'),
    ( 2, 'Ada Lane',      'Curiosity is the engine of learning.',                         0, '2026-02-10 10:15:00'),
    ( 3, 'Ada Lane',      'Write code for the next person who reads it.',                 0, '2026-03-18 14:30:00'),
    ( 4, 'Ada Lane',      'Done is better than perfect, but tested is better than done.', 0, '2026-05-02 08:45:00'),
    ( 5, 'Ada Lane',      'Ask the second question, not just the first.',                 0, '2026-07-21 16:00:00'),
    ( 6, 'Ada Lane',      '[deleted] Newest Ada quote, soft-deleted, must not appear.',   1, '2026-09-01 12:00:00'),
    ( 7, 'Ben Okafor',    'Patience turns problems into progress.',                       0, '2026-01-20 11:00:00'),
    ( 8, 'Ben Okafor',    'A clear plan beats a clever plan.',                            0, '2026-04-12 13:20:00'),
    ( 9, 'Ben Okafor',    'Tie test A: same timestamp, inserted first (lower Id).',       0, '2026-11-20 09:00:00'),
    (10, 'Ben Okafor',    'Tie test B: same timestamp, inserted second (higher Id).',     0, '2026-11-20 09:00:00'),
    (11, 'Chen Wei',      'Good questions open more doors than good answers.',            0, '2026-02-01 07:30:00'),
    (12, 'Chen Wei',      'Simplicity is a feature.',                                     0, '2026-03-03 09:45:00'),
    (13, 'Chen Wei',      'Measure twice, deploy once.',                                  0, '2026-06-14 18:10:00'),
    (14, 'Chen Wei',      'Every bug is a lesson in disguise.',                           0, '2026-10-05 10:00:00'),
    (15, 'Dana Ruiz',     'Teams win when everyone can see the scoreboard.',              0, '2026-01-11 08:00:00'),
    (16, 'Dana Ruiz',     'Feedback is a gift, even when it is wrapped badly.',           0, '2026-04-22 12:30:00'),
    (17, 'Dana Ruiz',     'Logs tell the story your code forgot to mention.',             0, '2026-08-08 14:00:00'),
    (18, 'Dana Ruiz',     'Name things for what they do, not how they do it.',            0, '2026-09-30 15:00:00'),
    (19, 'Dana Ruiz',     '[deleted] Newest Dana quote, soft-deleted, must not appear.',  1, '2026-12-01 09:00:00'),
    (20, 'Eli Brooks',    'Rest is part of the work.',                                    0, '2026-02-14 07:00:00'),
    (21, 'Eli Brooks',    'Read the error message twice before searching.',               0, '2026-05-19 10:40:00'),
    (22, 'Eli Brooks',    'The best time to write a test is before the bug.',             0, '2026-08-27 11:30:00'),
    (23, 'Farah Khan',    'Consistency beats intensity.',                                 0, '2026-03-09 09:00:00'),
    (24, 'Farah Khan',    'Clarity is kindness in writing.',                              0, '2026-06-01 13:15:00'),
    (25, 'Farah Khan',    'Start with why, then show how.',                               0, '2026-11-11 08:00:00'),
    (26, 'Gus Moreno',    'Slow is smooth, and smooth is fast.',                          0, '2026-01-28 16:20:00'),
    (27, 'Gus Moreno',    'Leave the campsite cleaner than you found it.',                0, '2026-04-04 11:11:00'),
    (28, 'Gus Moreno',    'Automate the boring parts first.',                             0, '2026-07-07 19:45:00'),
    (29, 'Hana Sato',     'A good default saves a thousand decisions.',                   0, '2026-03-25 08:30:00'),
    (30, 'Hana Sato',     'Small pull requests get better reviews.',                      0, '2026-10-18 06:15:00'),
    (31, 'Ivan Petrov',   'Data beats opinions, but context beats data.',                 0, '2026-02-22 12:00:00'),
    (32, 'Ivan Petrov',   'Indexes are promises you make to your queries.',               0, '2026-09-09 09:09:00'),
    (33, 'Jo Mensah',     'Kind words cost nothing and build everything.',                0, '2026-05-05 15:30:00'),
    (34, 'Jo Mensah',     'Learn the rule before you break it.',                          0, '2026-12-02 17:30:00'),
    (35, 'Kai Nolan',     'Focus is saying no to good ideas.',                            0, '2026-06-06 12:00:00'),
    (36, 'Kai Nolan',     '[deleted] Kai quote one, soft-deleted.',                       1, '2026-08-01 10:00:00'),
    (37, 'Kai Nolan',     '[deleted] Kai quote two, soft-deleted.',                       1, '2026-11-01 10:00:00'),
    (38, 'Lena Fischer',  'Write it down, or it did not happen.',                         0, '2026-04-30 10:30:00')
)
INSERT INTO "Quotes" ("Author", "Text", "IsDeleted", "CreatedAt", "OwnerKey")
SELECT s.Author, s.Text, s.IsDeleted, s.CreatedAt, NULL
FROM s
WHERE NOT EXISTS (
    SELECT 1
    FROM "Quotes" AS q
    WHERE q."Author" = s.Author
      AND q."Text"   = s.Text
)
-- Rows are inserted in this order, so "Tie test B" always gets a higher Id than "Tie test A".
ORDER BY s.SortOrder;

SELECT changes() AS RowsInserted;

COMMIT;
