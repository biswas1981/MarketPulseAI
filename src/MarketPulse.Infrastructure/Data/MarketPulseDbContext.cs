using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Infrastructure.Data;

public sealed class MarketPulseDbContext : DbContext
{
    public MarketPulseDbContext(DbContextOptions<MarketPulseDbContext> options)
        : base(options)
    {
    }

    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();

    public DbSet<CommandEntity> Commands => Set<CommandEntity>();

    public DbSet<CommandStepEntity> CommandSteps => Set<CommandStepEntity>();

    public DbSet<CommandArtifactEntity> CommandArtifacts => Set<CommandArtifactEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var audit = modelBuilder.Entity<AuditLogEntity>();
        audit.ToTable("AuditLogs");
        audit.HasKey(x => x.Id);
        audit.Property(x => x.Actor).HasMaxLength(128).IsRequired();
        audit.Property(x => x.Action).HasMaxLength(128).IsRequired();
        audit.Property(x => x.Resource).HasMaxLength(256).IsRequired();
        audit.Property(x => x.Details).HasMaxLength(4000).IsRequired();
        audit.Property(x => x.CorrelationId).HasMaxLength(64);
        audit.HasIndex(x => x.OccurredAtUtc);

        var command = modelBuilder.Entity<CommandEntity>();
        command.ToTable("Commands");
        command.HasKey(x => x.Id);
        command.Property(x => x.RawText).HasMaxLength(4000).IsRequired();
        command.Property(x => x.PrimaryIntent).HasMaxLength(64).IsRequired();
        command.Property(x => x.Status).HasMaxLength(32).IsRequired();
        command.Property(x => x.CurrentStepKey).HasMaxLength(64);
        command.Property(x => x.CurrentTask).HasMaxLength(256);
        command.Property(x => x.ApprovedBy).HasMaxLength(128);
        command.Property(x => x.ErrorMessage).HasMaxLength(2000);
        command.Property(x => x.ClassificationSummary).HasMaxLength(2000).IsRequired();
        command.Property(x => x.CorrelationId).HasMaxLength(64);
        command.HasIndex(x => x.CreatedAtUtc);

        var step = modelBuilder.Entity<CommandStepEntity>();
        step.ToTable("CommandSteps");
        step.HasKey(x => x.Id);
        step.Property(x => x.StepKey).HasMaxLength(64).IsRequired();
        step.Property(x => x.Title).HasMaxLength(256).IsRequired();
        step.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        step.Property(x => x.Status).HasMaxLength(32).IsRequired();
        step.Property(x => x.ErrorMessage).HasMaxLength(2000);
        step.Property(x => x.LogOutput).HasColumnType("nvarchar(max)");
        step.HasIndex(x => new { x.CommandId, x.Sequence });
        step.HasOne(x => x.Command).WithMany(x => x.Steps).HasForeignKey(x => x.CommandId).OnDelete(DeleteBehavior.Cascade);

        var artifact = modelBuilder.Entity<CommandArtifactEntity>();
        artifact.ToTable("CommandArtifacts");
        artifact.HasKey(x => x.Id);
        artifact.Property(x => x.ArtifactType).HasMaxLength(64).IsRequired();
        artifact.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        artifact.Property(x => x.RelativePath).HasMaxLength(512).IsRequired();
        artifact.Property(x => x.ContentType).HasMaxLength(128).IsRequired();
        artifact.HasIndex(x => x.CommandId);
        artifact.HasOne(x => x.Command).WithMany(x => x.Artifacts).HasForeignKey(x => x.CommandId).OnDelete(DeleteBehavior.Cascade);
    }
}
