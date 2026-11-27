using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Elsa.Extensions.Drools.Persistence.EFCore;

// Used only by the `dotnet ef migrations` design-time tooling.
// The connection string here is never used at runtime — the host supplies its own
// via DroolsFeature.UseEntityFrameworkCoreStore(...).
public class DroolsDecisionsDbContextFactory : IDesignTimeDbContextFactory<DroolsDecisionsDbContext>
{
    public DroolsDecisionsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<DroolsDecisionsDbContext>();
        optionsBuilder.UseSqlite("Data Source=design-time.db");
        return new DroolsDecisionsDbContext(optionsBuilder.Options);
    }
}
