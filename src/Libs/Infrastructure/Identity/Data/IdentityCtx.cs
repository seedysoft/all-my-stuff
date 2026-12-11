using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public class IdentityCtx : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<Entities.AppUser, Entities.AppRole, Guid>
{
    protected IdentityCtx() : base() => ChangeTracker?.LazyLoadingEnabled = false;
    public IdentityCtx(DbContextOptions options) : base(options) => ChangeTracker?.LazyLoadingEnabled = false;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        int Retries = 2;

        while (Retries > 0)
        {
            try
            {
                return base.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteErrorCode == 5)
            {
                Retries--;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
