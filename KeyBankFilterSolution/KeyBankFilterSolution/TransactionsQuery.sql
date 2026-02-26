---- -- This query retrieves the top 3 transactions by amount for each account within the last 30 days.

DECLARE @StartDate DATETIME = DATEADD(DAY, -30, GETDATE());

WITH Ranked AS
(
    SELECT *,
           ROW_NUMBER() OVER (
               PARTITION BY AccountId
               ORDER BY Amount DESC
           ) AS rn
    FROM Transactions
    WHERE TransactionDate >= @StartDate
)
SELECT *
FROM Ranked
WHERE rn <= 3
ORDER BY AccountId, Amount DESC;

----- 2nd Query: This query retrieves distinct AccountIds that have transactions in the year 2025.

SELECT DISTINCT AccountId
FROM Transactions
WHERE TransactionDate >= '2025-01-01'
  AND TransactionDate <  '2026-01-01';
  