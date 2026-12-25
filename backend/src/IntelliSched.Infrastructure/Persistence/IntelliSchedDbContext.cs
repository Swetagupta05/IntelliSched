using IntelliSched.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IntelliSched.Infrastructure.Persistence;

public sealed class IntelliSchedDbContext : DbContext
{
    public IntelliSchedDbContext(DbContextOptions<IntelliSchedDbContext> options) : base(options) { }

    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobDependency> JobDependencies => Set<JobDependency>();
    public DbSet<Resource> Resources => Set<Resource>();
    public DbSet<ResourceCapability> ResourceCapabilities => Set<ResourceCapability>();
    public DbSet<ResourceReservation> ResourceReservations => Set<ResourceReservation>();
    public DbSet<Schedule> Schedules => Set<Schedule>();
    public DbSet<ScheduleItem> ScheduleItems => Set<ScheduleItem>();
    public DbSet<ScheduleRun> ScheduleRuns => Set<ScheduleRun>();
    public DbSet<JobExecution> JobExecutions => Set<JobExecution>();
    public DbSet<ExecutionAttempt> ExecutionAttempts => Set<ExecutionAttempt>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Role>(b =>
        {
            b.ToTable("Roles");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(50).IsRequired();
            b.HasIndex(x => x.Name).IsUnique();
            b.HasData(
                new Role(Role.AdminId, "Admin", "Full administrative access"),
                new Role(Role.OperatorId, "Operator", "Can manage jobs, resources, schedules, and executions"),
                new Role(Role.ViewerId, "Viewer", "Read-only access to schedules and analytics")
            );
        });

        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("Users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Username).HasMaxLength(100).IsRequired();
            b.Property(x => x.Email).HasMaxLength(255).IsRequired();
            b.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => x.Username).IsUnique();
            b.HasIndex(x => x.Email).IsUnique();
            b.HasOne(x => x.Role).WithMany().HasForeignKey(x => x.RoleId);
        });

        modelBuilder.Entity<Job>(b =>
        {
            b.ToTable("Jobs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.Property(x => x.RequiredCapabilitiesJson).HasMaxLength(1000);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.Ignore(x => x.RequiredCapabilities);
            b.HasMany(x => x.Dependencies).WithOne().HasForeignKey(d => d.JobId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<JobDependency>(b =>
        {
            b.ToTable("JobDependencies");
            b.HasKey(x => new { x.JobId, x.PrerequisiteJobId });
        });

        modelBuilder.Entity<Resource>(b =>
        {
            b.ToTable("Resources");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(120).IsRequired();
            b.HasIndex(x => x.Name).IsUnique();
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasMany(x => x.Capabilities).WithOne().HasForeignKey(c => c.ResourceId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ResourceCapability>(b =>
        {
            b.ToTable("ResourceCapabilities");
            b.HasKey(x => x.Id);
            b.Property(x => x.CapabilityName).HasMaxLength(100).IsRequired();
            b.HasIndex(x => new { x.ResourceId, x.CapabilityName }).IsUnique();
        });

        modelBuilder.Entity<ResourceReservation>(b =>
        {
            b.ToTable("ResourceReservations");
            b.HasKey(x => x.Id);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasIndex(x => new { x.ResourceId, x.StartTime, x.EndTime });
        });

        modelBuilder.Entity<Schedule>(b =>
        {
            b.ToTable("Schedules");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.ScheduleId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScheduleItem>(b =>
        {
            b.ToTable("ScheduleItems");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.ScheduleId, x.JobId }).IsUnique();
        });

        modelBuilder.Entity<ScheduleRun>(b =>
        {
            b.ToTable("ScheduleRuns");
            b.HasKey(x => x.Id);
            b.Property(x => x.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<JobExecution>(b =>
        {
            b.ToTable("JobExecutions");
            b.HasKey(x => x.Id);
            b.Property(x => x.RowVersion).IsRowVersion();
            b.HasMany(x => x.Attempts).WithOne().HasForeignKey(a => a.JobExecutionId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExecutionAttempt>(b =>
        {
            b.ToTable("ExecutionAttempts");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.JobExecutionId, x.AttemptNumber }).IsUnique();
        });

        modelBuilder.Entity<AuditEvent>(b =>
        {
            b.ToTable("AuditEvents");
            b.HasKey(x => x.Id);
            b.Property(x => x.Action).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            b.Property(x => x.EntityId).HasMaxLength(100).IsRequired();
            b.HasIndex(x => x.OccurredAtUtc);
        });
    }
}
