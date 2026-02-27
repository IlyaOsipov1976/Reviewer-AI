using Microsoft.EntityFrameworkCore;

namespace ReviewerAi.Api;

public class ReviewerAiDbContext(DbContextOptions<ReviewerAiDbContext> options) : DbContext(options)
{
    public DbSet<ReviewEntity> Reviews => Set<ReviewEntity>();
    public DbSet<FindingEntity> Findings => Set<FindingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ReviewEntity>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.DeliveryId).IsUnique();
            e.HasIndex(r => new { r.Owner, r.Repo, r.PrNumber });
            e.HasIndex(r => r.CreatedAt);
            e.Property(r => r.CreatedAt).HasDefaultValueSql("now()");
            e.Property(r => r.Status).HasConversion<string>();
        });

        modelBuilder.Entity<FindingEntity>(e =>
        {
            e.HasKey(f => f.Id);
            e.HasOne(f => f.Review)
             .WithMany(r => r.Findings)
             .HasForeignKey(f => f.ReviewId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(f => f.ReviewId);
            e.HasIndex(f => new { f.ReviewId, f.Ordinal });
        });
    }
}
