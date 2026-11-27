using Microsoft.EntityFrameworkCore;

namespace Elsa.Extensions.Drools.Persistence.EFCore;

/// <summary>
/// EF Core DbContext for DMN version history only.
/// The Decisions table (redundant copy of DMN content) has been removed —
/// /dmn-files/ on disk is the single source of truth for DMN content.
/// </summary>
public class DroolsDecisionsDbContext(DbContextOptions<DroolsDecisionsDbContext> options) : DbContext(options)
{
    public DbSet<DecisionVersionEntity> DecisionVersions => Set<DecisionVersionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DecisionVersionEntity>(builder =>
        {
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedOnAdd();
            builder.Property(x => x.DecisionKey).HasMaxLength(256).IsRequired();
            builder.Property(x => x.Content).IsRequired();
            builder.HasIndex(x => x.DecisionKey);
        });
    }
}
