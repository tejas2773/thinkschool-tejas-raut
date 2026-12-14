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
