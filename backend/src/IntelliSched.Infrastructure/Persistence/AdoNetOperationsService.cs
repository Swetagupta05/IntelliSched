using System.Data;
using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace IntelliSched.Infrastructure.Persistence;

/// <summary>
/// Selected ADO.NET implementation for:
/// 1) Serializable, conflict-checked schedule publication with resource reservations and execution creation.
/// 2) High-performance multi-table CTE + window function analytics queries.
/// </summary>
public sealed class AdoNetOperationsService : IConcurrencySafeSchedulePublisher, IAnalyticsQueryService
{
    private readonly string _connectionString;

    public AdoNetOperationsService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
    }

    public async Task PublishWithReservationsAsync(
        Schedule schedule,
        IReadOnlyList<ResourceReservation> reservations,
        CancellationToken cancellationToken = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            // 1. Verify no overlapping active reservations exist for any target resource window
            const string conflictSql = @"
                SELECT COUNT(1)
                FROM dbo.ResourceReservations WITH (UPDLOCK, HOLDLOCK)
                WHERE ResourceId = @ResourceId
                  AND IsActive = 1
                  AND StartTime < @EndTime
                  AND EndTime > @StartTime;";

            foreach (var res in reservations)
            {
                await using var checkCmd = new SqlCommand(conflictSql, conn, tx);
                checkCmd.Parameters.Add("@ResourceId", SqlDbType.UniqueIdentifier).Value = res.ResourceId;
                checkCmd.Parameters.Add("@StartTime", SqlDbType.BigInt).Value = res.StartTime;
                checkCmd.Parameters.Add("@EndTime", SqlDbType.BigInt).Value = res.EndTime;

                var conflicts = Convert.ToInt32(await checkCmd.ExecuteScalarAsync(cancellationToken));
                if (conflicts > 0)
                {
                    throw new ConcurrencyConflictException(
                        $"Resource '{res.ResourceId}' already has an active reservation overlapping [{res.StartTime}, {res.EndTime}].");
                }
            }

            // 2. Optimistic concurrency check on Schedule RowVersion & status update
            const string updateScheduleSql = @"
                UPDATE dbo.Schedules
                SET Status = @Status,
                    PublishedAtUtc = @PublishedAtUtc,
                    PublishedByUserId = @PublishedByUserId,
                    UpdatedAtUtc = SYSUTCDATETIME()
                WHERE Id = @Id AND RowVersion = @RowVersion;";

            await using (var schedCmd = new SqlCommand(updateScheduleSql, conn, tx))
            {
                schedCmd.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = schedule.Id;
                schedCmd.Parameters.Add("@Status", SqlDbType.Int).Value = (int)ScheduleStatus.Published;
                schedCmd.Parameters.Add("@PublishedAtUtc", SqlDbType.DateTime2).Value = schedule.PublishedAtUtc ?? DateTime.UtcNow;
                schedCmd.Parameters.Add("@PublishedByUserId", SqlDbType.UniqueIdentifier).Value = (object?)schedule.PublishedByUserId ?? DBNull.Value;
                schedCmd.Parameters.Add("@RowVersion", SqlDbType.Binary, 8).Value = schedule.RowVersion;

                var rows = await schedCmd.ExecuteNonQueryAsync(cancellationToken);
                if (rows == 0)
                    throw new ConcurrencyConflictException("Schedule was modified concurrently by another user.");
            }

            // 3. Insert reservations
            const string insertResSql = @"
                INSERT INTO dbo.ResourceReservations (Id, ResourceId, ScheduleId, JobId, StartTime, EndTime, IsActive, CreatedAtUtc)
                VALUES (@Id, @ResourceId, @ScheduleId, @JobId, @StartTime, @EndTime, 1, SYSUTCDATETIME());";

            foreach (var res in reservations)
            {
                await using var resCmd = new SqlCommand(insertResSql, conn, tx);
                resCmd.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = res.Id;
                resCmd.Parameters.Add("@ResourceId", SqlDbType.UniqueIdentifier).Value = res.ResourceId;
                resCmd.Parameters.Add("@ScheduleId", SqlDbType.UniqueIdentifier).Value = res.ScheduleId;
                resCmd.Parameters.Add("@JobId", SqlDbType.UniqueIdentifier).Value = res.JobId;
                resCmd.Parameters.Add("@StartTime", SqlDbType.BigInt).Value = res.StartTime;
                resCmd.Parameters.Add("@EndTime", SqlDbType.BigInt).Value = res.EndTime;
                await resCmd.ExecuteNonQueryAsync(cancellationToken);
            }

            // 4. Mark scheduled jobs (only if Pending or Failed) & create queued JobExecution records
            const string markJobSql = "UPDATE dbo.Jobs SET Status = @Status, UpdatedAtUtc = SYSUTCDATETIME() WHERE Id = @JobId AND Status IN (0, 4);";
            const string insertExecSql = @"
                INSERT INTO dbo.JobExecutions (Id, JobId, ScheduleId, ResourceId, Status, AttemptCount, LastFailureClassification, CreatedAtUtc)
                VALUES (@Id, @JobId, @ScheduleId, @ResourceId, @Status, 0, 0, SYSUTCDATETIME());";

            foreach (var item in schedule.Items)
            {
                await using (var jobCmd = new SqlCommand(markJobSql, conn, tx))
                {
                    jobCmd.Parameters.Add("@Status", SqlDbType.Int).Value = (int)JobStatus.Scheduled;
                    jobCmd.Parameters.Add("@JobId", SqlDbType.UniqueIdentifier).Value = item.JobId;
                    var jobRows = await jobCmd.ExecuteNonQueryAsync(cancellationToken);
                    if (jobRows == 0)
                        throw new ConcurrencyConflictException($"Job '{item.JobId}' is no longer eligible for scheduling (already scheduled, running, or completed).");
                }

                await using (var execCmd = new SqlCommand(insertExecSql, conn, tx))
                {
                    execCmd.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = Guid.NewGuid();
                    execCmd.Parameters.Add("@JobId", SqlDbType.UniqueIdentifier).Value = item.JobId;
                    execCmd.Parameters.Add("@ScheduleId", SqlDbType.UniqueIdentifier).Value = schedule.Id;
                    execCmd.Parameters.Add("@ResourceId", SqlDbType.UniqueIdentifier).Value = (object?)item.ResourceId ?? DBNull.Value;
                    execCmd.Parameters.Add("@Status", SqlDbType.Int).Value = (int)ExecutionStatus.Queued;
                    await execCmd.ExecuteNonQueryAsync(cancellationToken);
                }
            }

            await tx.CommitAsync(cancellationToken);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<SystemAnalyticsSnapshot> GetSystemAnalyticsAsync(CancellationToken cancellationToken = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(cancellationToken);

        const string jobStatsSql = @"
            SELECT
                COUNT(*) AS TotalJobs,
                SUM(CASE WHEN Status = 0 THEN 1 ELSE 0 END) AS PendingJobs,
                SUM(CASE WHEN Status = 1 THEN 1 ELSE 0 END) AS ScheduledJobs,
                SUM(CASE WHEN Status = 2 THEN 1 ELSE 0 END) AS RunningJobs,
                SUM(CASE WHEN Status = 3 THEN 1 ELSE 0 END) AS CompletedJobs,
                SUM(CASE WHEN Status = 4 THEN 1 ELSE 0 END) AS FailedJobs
            FROM dbo.Jobs
            WHERE IsArchived = 0;";

        int total = 0, pending = 0, scheduled = 0, running = 0, completed = 0, failed = 0;
        await using (var cmd = new SqlCommand(jobStatsSql, conn))
        await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
        {
            if (await reader.ReadAsync(cancellationToken))
            {
                total = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                pending = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                scheduled = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                running = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                completed = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                failed = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
            }
        }

        const string algoSql = @"
            WITH SuccessfulRuns AS (
                SELECT
                    s.Algorithm,
                    s.AverageWaitingTime,
                    s.AverageTurnaroundTime,
                    s.CpuUtilization,
                    s.DeadlineMisses,
                    AVG(s.CpuUtilization) OVER () AS GlobalAvgUtilization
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
                AVG(AverageWaitingTime) AS AvgWait,
                AVG(AverageTurnaroundTime) AS AvgTurnaround,
                AVG(CpuUtilization) AS AvgCpu,
                SUM(DeadlineMisses) AS TotalMisses
            FROM SuccessfulRuns
            GROUP BY Algorithm
            ORDER BY AvgWait ASC;";

        var comparisons = new List<AlgorithmComparisonRow>();
        int totalMisses = 0;
        double sumUtil = 0;

        await using (var cmd = new SqlCommand(algoSql, conn))
        await using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var row = new AlgorithmComparisonRow(
                    reader.GetString(0),
                    reader.GetInt32(1),
                    reader.GetDouble(2),
                    reader.GetDouble(3),
                    reader.GetDouble(4),
                    reader.GetInt32(5));
                comparisons.Add(row);
                totalMisses += row.TotalDeadlineMisses;
                sumUtil += row.AverageCpuUtilization;
            }
        }

        var avgUtil = comparisons.Count > 0 ? sumUtil / comparisons.Count : 0.0;
        return new SystemAnalyticsSnapshot(total, pending, scheduled, running, completed, failed, avgUtil, totalMisses, comparisons);
    }
}
