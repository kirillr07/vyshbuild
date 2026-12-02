using FileAnalysisService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FileAnalysisService.Data;

public class AnalysisDbContext(DbContextOptions<AnalysisDbContext> options) : DbContext(options)
{
    public DbSet<BuildReportEntity> BuildReports => Set<BuildReportEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BuildReportEntity>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.AssignmentId);
            entity.HasIndex(x => x.SubmissionId).IsUnique();
            entity.Property(x => x.AssignmentId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.StudentName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(1000).IsRequired();
        });
    }
}
