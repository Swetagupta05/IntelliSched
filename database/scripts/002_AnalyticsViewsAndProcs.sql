-- Analytics Views & Concurrency-Safe Stored Procedures (002_AnalyticsViewsAndProcs.sql)

CREATE OR ALTER VIEW dbo.vw_AlgorithmPerformanceSummary
AS
WITH RankedRuns AS (
    SELECT
        s.Algorithm,
        s.AverageWaitingTime,
        s.AverageTurnaroundTime,
        s.CpuUtilization,
        s.DeadlineMisses,
        DENSE_RANK() OVER (PARTITION BY s.Algorithm ORDER BY s.CreatedAtUtc DESC) AS RecencyRank
    FROM dbo.Schedules s
    INNER JOIN dbo.ScheduleRuns sr ON sr.ScheduleId = s.Id
    WHERE sr.Succeeded = 1
)
SELECT
    CASE Algorithm
        WHEN 0 THEN 'FCFS'
        WHEN 1 THEN 'SJF'
        WHEN 2 THEN 'PRIORITY'
        WHEN 3 THEN 'ROUND_ROBIN'
        WHEN 4 THEN 'EDF'
        ELSE 'UNKNOWN'
    END AS AlgorithmName,
    COUNT(*) AS RunCount,
    AVG(AverageWaitingTime) AS AvgWaitingTime,
    AVG(AverageTurnaroundTime) AS AvgTurnaroundTime,
    AVG(CpuUtilization) AS AvgCpuUtilization,
    SUM(DeadlineMisses) AS TotalDeadlineMisses
FROM RankedRuns
GROUP BY Algorithm;
GO
