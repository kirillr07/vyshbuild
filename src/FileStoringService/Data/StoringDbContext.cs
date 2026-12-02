using FileStoringService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace FileStoringService.Data;

public class StoringDbContext(DbContextOptions<StoringDbContext> options) : DbContext(options)
{
    public DbSet<SubmissionEntity> Submissions => Set<SubmissionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SubmissionEntity>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.FileId).IsUnique();
            entity.Property(x => x.StudentName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.AssignmentId).HasMaxLength(100).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
        });
    }
}
