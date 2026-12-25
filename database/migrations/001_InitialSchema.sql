-- IntelliSched SQL Server Initial Schema (001_InitialSchema.sql)
-- Target: Microsoft SQL Server 2022+

CREATE TABLE dbo.Roles (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Name NVARCHAR(50) NOT NULL UNIQUE,
    Description NVARCHAR(250) NOT NULL
);

CREATE TABLE dbo.Users (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    RoleId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Roles(Id),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE TABLE dbo.Jobs (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NULL,
    ArrivalTime BIGINT NOT NULL CHECK (ArrivalTime >= 0),
    BurstDuration BIGINT NOT NULL CHECK (BurstDuration > 0),
    Priority INT NOT NULL CHECK (Priority >= 0),
    Deadline BIGINT NOT NULL CHECK (Deadline = 0 OR Deadline >= ArrivalTime),
    Preemptible BIT NOT NULL DEFAULT 0,
    MaxRetries INT NOT NULL CHECK (MaxRetries >= 0),
    Status INT NOT NULL CHECK (Status BETWEEN 0 AND 5),
    IsArchived BIT NOT NULL DEFAULT 0,
    RequiredCapabilitiesJson NVARCHAR(1000) NOT NULL DEFAULT '',
    CreatedByUserId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Users(Id),
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE INDEX IX_Jobs_Status_ArrivalTime ON dbo.Jobs(Status, ArrivalTime) WHERE IsArchived = 0;

CREATE TABLE dbo.JobDependencies (
    JobId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Jobs(Id) ON DELETE NO ACTION,
    PrerequisiteJobId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Jobs(Id) ON DELETE NO ACTION,
    CONSTRAINT PK_JobDependencies PRIMARY KEY (JobId, PrerequisiteJobId),
    CONSTRAINT CK_JobDependencies_NoSelf CHECK (JobId <> PrerequisiteJobId)
);

CREATE TABLE dbo.Resources (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Name NVARCHAR(120) NOT NULL UNIQUE,
    Description NVARCHAR(500) NULL,
    AvailableFrom BIGINT NOT NULL CHECK (AvailableFrom >= 0),
    AvailableUntil BIGINT NOT NULL CHECK (AvailableUntil = 0 OR AvailableUntil > AvailableFrom),
    Status INT NOT NULL CHECK (Status BETWEEN 0 AND 2),
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE TABLE dbo.ResourceCapabilities (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ResourceId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Resources(Id) ON DELETE CASCADE,
    CapabilityName NVARCHAR(100) NOT NULL,
    CONSTRAINT UQ_ResourceCapabilities UNIQUE (ResourceId, CapabilityName)
);

CREATE TABLE dbo.Schedules (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL,
    Algorithm INT NOT NULL CHECK (Algorithm BETWEEN 0 AND 4),
    TimeQuantum INT NOT NULL CHECK (TimeQuantum > 0),
    Status INT NOT NULL CHECK (Status BETWEEN 0 AND 3),
    CreatedByUserId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Users(Id),
    PublishedAtUtc DATETIME2 NULL,
    PublishedByUserId UNIQUEIDENTIFIER NULL REFERENCES dbo.Users(Id),
    AverageWaitingTime FLOAT NOT NULL,
    AverageTurnaroundTime FLOAT NOT NULL,
    AverageResponseTime FLOAT NOT NULL,
    Makespan BIGINT NOT NULL,
    Throughput FLOAT NOT NULL,
    DeadlineMisses INT NOT NULL,
    CpuUtilization FLOAT NOT NULL,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE TABLE dbo.ScheduleItems (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ScheduleId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Schedules(Id) ON DELETE CASCADE,
    JobId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Jobs(Id),
    ResourceId UNIQUEIDENTIFIER NULL REFERENCES dbo.Resources(Id),
    StartTime BIGINT NOT NULL CHECK (StartTime >= 0),
    EndTime BIGINT NOT NULL CHECK (EndTime > StartTime),
    WaitingTime BIGINT NOT NULL CHECK (WaitingTime >= 0),
    TurnaroundTime BIGINT NOT NULL CHECK (TurnaroundTime > 0),
    ResponseTime BIGINT NOT NULL CHECK (ResponseTime >= 0),
    DeadlineMissed BIT NOT NULL DEFAULT 0,
    CONSTRAINT UQ_ScheduleItems_Schedule_Job UNIQUE (ScheduleId, JobId)
);

CREATE TABLE dbo.ScheduleRuns (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ScheduleId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Schedules(Id) ON DELETE CASCADE,
    Algorithm INT NOT NULL,
    EngineDurationMs BIGINT NOT NULL,
    Succeeded BIT NOT NULL,
    WarningsJson NVARCHAR(MAX) NULL,
    ErrorMessage NVARCHAR(1000) NULL,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE TABLE dbo.ResourceReservations (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    ResourceId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Resources(Id),
    ScheduleId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Schedules(Id),
    JobId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Jobs(Id),
    StartTime BIGINT NOT NULL CHECK (StartTime >= 0),
    EndTime BIGINT NOT NULL CHECK (EndTime > StartTime),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE INDEX IX_ResourceReservations_Active_Window
    ON dbo.ResourceReservations(ResourceId, StartTime, EndTime)
    WHERE IsActive = 1;

CREATE TABLE dbo.JobExecutions (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    JobId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Jobs(Id),
    ScheduleId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.Schedules(Id),
    ResourceId UNIQUEIDENTIFIER NULL REFERENCES dbo.Resources(Id),
    Status INT NOT NULL CHECK (Status BETWEEN 0 AND 4),
    AttemptCount INT NOT NULL DEFAULT 0,
    StartedAtUtc DATETIME2 NULL,
    CompletedAtUtc DATETIME2 NULL,
    LastFailureClassification INT NOT NULL DEFAULT 0,
    LastErrorMessage NVARCHAR(2000) NULL,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RowVersion ROWVERSION NOT NULL
);

CREATE TABLE dbo.ExecutionAttempts (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    JobExecutionId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.JobExecutions(Id) ON DELETE CASCADE,
    AttemptNumber INT NOT NULL CHECK (AttemptNumber >= 1),
    Status INT NOT NULL CHECK (Status BETWEEN 0 AND 4),
    StartedAtUtc DATETIME2 NOT NULL,
    FinishedAtUtc DATETIME2 NULL,
    FailureClassification INT NOT NULL DEFAULT 0,
    ErrorMessage NVARCHAR(2000) NULL,
    CONSTRAINT UQ_ExecutionAttempts_Number UNIQUE (JobExecutionId, AttemptNumber)
);

CREATE TABLE dbo.AuditEvents (
    Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    OccurredAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Action NVARCHAR(100) NOT NULL,
    EntityType NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(100) NOT NULL,
    UserId UNIQUEIDENTIFIER NULL REFERENCES dbo.Users(Id),
    DetailsJson NVARCHAR(MAX) NULL,
    CorrelationId NVARCHAR(100) NULL
);

CREATE INDEX IX_AuditEvents_OccurredAt ON dbo.AuditEvents(OccurredAtUtc DESC);
