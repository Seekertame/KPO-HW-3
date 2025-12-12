using Microsoft.EntityFrameworkCore;

namespace FileAnalysis.Api.Data;

public sealed class AntiplagDbContext : DbContext
{
    public AntiplagDbContext(DbContextOptions<AntiplagDbContext> options) : base(options) { }

    public DbSet<WorkSubmission> Works => Set<WorkSubmission>();
    public DbSet<AnalysisReport> Reports => Set<AnalysisReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkSubmission>()
            .HasIndex(x => x.FileHash);

        modelBuilder.Entity<WorkSubmission>()
            .Property(x => x.Student).HasMaxLength(200);

        modelBuilder.Entity<WorkSubmission>()
            .Property(x => x.Assignment).HasMaxLength(200);
    }
}

public sealed class WorkSubmission
{
    public Guid Id { get; set; }
    public string Student { get; set; } = default!;
    public string Assignment { get; set; } = default!;
    public DateTimeOffset SubmittedAt { get; set; }

    public string FileId { get; set; } = default!;
    public string OriginalFileName { get; set; } = default!;
    public string FileHash { get; set; } = default!;
}

public sealed class AnalysisReport
{
    public Guid Id { get; set; }
    public Guid WorkId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public bool IsPlagiarized { get; set; }
    public string Reason { get; set; } = default!;
    public Guid? SimilarWorkId { get; set; }

    public string ReportPath { get; set; } = default!;
}
