using IntelliSched.Domain.Entities;
using IntelliSched.Domain.Enums;
using IntelliSched.Domain.Exceptions;
using IntelliSched.Domain.Interfaces;
using IntelliSched.Infrastructure.EngineClient;
using IntelliSched.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xunit;

namespace IntelliSched.IntegrationTests;

public sealed class CrossLanguageAndSqlIntegrationTests
{
    private static string? ResolveEnginePath()
    {
        var envPath = Environment.GetEnvironmentVariable("INTELLISCHED_ENGINE_PATH");
        if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
            return envPath;

        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../engine/build/intellisched_engine")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../engine/build/Release/intellisched_engine.exe"))
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    [Theory]
    [InlineData(SchedulingAlgorithm.Fcfs)]
    [InlineData(SchedulingAlgorithm.Sjf)]
    [InlineData(SchedulingAlgorithm.Priority)]
    [InlineData(SchedulingAlgorithm.RoundRobin)]
    [InlineData(SchedulingAlgorithm.Edf)]
    public async Task CppEngineClient_ExecutesRealBinary_ForAllAlgorithms(SchedulingAlgorithm algorithm)
    {
        var enginePath = ResolveEnginePath();
        if (enginePath is null)
            return; // Skipped only when C++ binary is absent in local-only environment

        var client = new CppSchedulingEngineClient(Options.Create(new SchedulingEngineOptions
        {
            ExecutablePath = enginePath,
            TimeoutMs = 5000,
            MaxOutputBytes = 1024 * 1024
        }));

        var req = new EngineScheduleRequest(
            algorithm,
            TimeQuantum: 2,
            Jobs: new[]
            {
                new EngineJobInput("j1", "Job 1", 0, 5, 2, 10, false, Array.Empty<string>(), Array.Empty<string>()),
                new EngineJobInput("j2", "Job 2", 0, 2, 1, 6, false, Array.Empty<string>(), Array.Empty<string>())
            },
            Resources: Array.Empty<EngineResourceInput>());

        var res = await client.ExecuteAsync(req);
        Assert.Equal("1.0", res.ContractVersion);
        Assert.Equal("success", res.Status);
        Assert.Equal(2, res.Schedule.Count);
        Assert.Equal(2, res.Metrics.CompletedJobs);
    }

    [Fact]
    public async Task CppEngineClient_EmptyJobs_ReturnsZeroMetrics()
    {
        var enginePath = ResolveEnginePath();
        if (enginePath is null)
            return;

        var client = new CppSchedulingEngineClient(Options.Create(new SchedulingEngineOptions
        {
            ExecutablePath = enginePath,
            TimeoutMs = 5000
        }));

        var req = new EngineScheduleRequest(SchedulingAlgorithm.Fcfs, 4, Array.Empty<EngineJobInput>(), Array.Empty<EngineResourceInput>());
        var res = await client.ExecuteAsync(req);
        Assert.Equal("success", res.Status);
        Assert.Empty(res.Schedule);
        Assert.Equal(0, res.Metrics.TotalJobs);
    }

    [Fact]
    public async Task CppEngineClient_CyclicDependencies_ThrowsStructuredError()
    {
        var enginePath = ResolveEnginePath();
        if (enginePath is null)
            return;

        var client = new CppSchedulingEngineClient(Options.Create(new SchedulingEngineOptions
        {
            ExecutablePath = enginePath,
            TimeoutMs = 5000
        }));

        var req = new EngineScheduleRequest(
            SchedulingAlgorithm.Fcfs,
            4,
            new[]
            {
                new EngineJobInput("j1", "J1", 0, 5, 1, 10, false, Array.Empty<string>(), new[] { "j2" }),
                new EngineJobInput("j2", "J2", 0, 5, 1, 10, false, Array.Empty<string>(), new[] { "j1" })
            },
            Array.Empty<EngineResourceInput>());

        var ex = await Assert.ThrowsAsync<DomainValidationException>(() => client.ExecuteAsync(req));
        Assert.Equal("DEPENDENCY_CYCLE", ex.Code);
    }

    [Fact]
    public async Task SqlServer_EfCoreAndAdoNet_PersistAndPreventConflictingReservations()
    {
        var connStr = Environment.GetEnvironmentVariable("INTELLISCHED_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connStr))
            return;

        // Wait for SQL Server readiness and execute DDL, Views, and Seed scripts
        var masterBuilder = new SqlConnectionStringBuilder(connStr) { InitialCatalog = "master" };
        for (int attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                await using var probe = new SqlConnection(masterBuilder.ConnectionString);
                await probe.OpenAsync();
                await using var createDb = new SqlCommand("IF DB_ID('IntelliSchedDb') IS NULL CREATE DATABASE IntelliSchedDb;", probe);
                await createDb.ExecuteNonQueryAsync();
                break;
            }
            catch when (attempt < 29)
            {
                await Task.Delay(2000);
            }
        }

        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "database")))
        {
            dir = dir.Parent;
        }
        var repoRoot = dir?.FullName ?? throw new DirectoryNotFoundException("Could not locate repository root containing 'database' directory.");
        var sqlScripts = new[]
        {
            Path.Combine(repoRoot, "database/migrations/001_InitialSchema.sql"),
            Path.Combine(repoRoot, "database/scripts/002_AnalyticsViewsAndProcs.sql"),
            Path.Combine(repoRoot, "database/scripts/003_SeedData.sql")
        };

        await using (var sqlConn = new SqlConnection(connStr))
        {
            await sqlConn.OpenAsync();
            foreach (var scriptPath in sqlScripts)
            {
                var sqlText = await File.ReadAllTextAsync(scriptPath);
                var batches = sqlText.Split(new[] { "\r\nGO", "\nGO" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var batch in batches)
                {
                    var trimmed = batch.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed)) continue;
                    await using var cmd = new SqlCommand(trimmed, sqlConn);
                    await cmd.ExecuteNonQueryAsync();
                }
            }

            await using var tableCheck = new SqlCommand("SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE';", sqlConn);
            var tableCount = Convert.ToInt32(await tableCheck.ExecuteScalarAsync());
            Assert.Equal(13, tableCount);
        }

        var options = new DbContextOptionsBuilder<IntelliSchedDbContext>()
            .UseSqlServer(connStr)
            .Options;

        await using var db = new IntelliSchedDbContext(options);
        var user = new User($"ci_{Guid.NewGuid():N}"[..16], $"{Guid.NewGuid():N}@ci.local", "hash", Role.OperatorId);
        db.Users.Add(user);

        var resource = new Resource($"node-{Guid.NewGuid():N}"[..16], "CI Node", 0, 1000, new[] { "cpu" });
        db.Resources.Add(resource);

        var job = new Job("CI-Job", null, 0, 5, 1, 20, false, 2, user.Id);
        db.Jobs.Add(job);

        var schedule = new Schedule("CI-Schedule", SchedulingAlgorithm.Fcfs, 4, user.Id);
        schedule.PopulateItems(
            new[] { new ScheduleItem(schedule.Id, job.Id, resource.Id, 0, 5, 0, 5, 0, false) },
            0, 5, 0, 5, 0.2, 0, 100.0);
        db.Schedules.Add(schedule);
        await db.SaveChangesAsync();

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = connStr })
            .Build();
        var ado = new AdoNetOperationsService(config);

        schedule.Publish(user.Id);
        var reservation = new ResourceReservation(resource.Id, schedule.Id, job.Id, 0, 5);
        await ado.PublishWithReservationsAsync(schedule, new[] { reservation });

        // Competing schedule attempting to reserve overlapping window on the same resource must fail
        var competingJob = new Job("CI-Job-2", null, 0, 4, 1, 20, false, 2, user.Id);
        db.Jobs.Add(competingJob);
        var competingSchedule = new Schedule("CI-Schedule-2", SchedulingAlgorithm.Fcfs, 4, user.Id);
        competingSchedule.PopulateItems(
            new[] { new ScheduleItem(competingSchedule.Id, competingJob.Id, resource.Id, 2, 6, 2, 6, 2, false) },
            2, 6, 2, 6, 0.2, 0, 100.0);
        db.Schedules.Add(competingSchedule);
        await db.SaveChangesAsync();

        competingSchedule.Publish(user.Id);
        var conflictingRes = new ResourceReservation(resource.Id, competingSchedule.Id, competingJob.Id, 2, 6);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            ado.PublishWithReservationsAsync(competingSchedule, new[] { conflictingRes }));

        var snapshot = await ado.GetSystemAnalyticsAsync();
        Assert.True(snapshot.TotalJobs >= 2);
    }
}
