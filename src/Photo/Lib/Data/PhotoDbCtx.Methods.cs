using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.Data;

public partial class PhotoDbCtx : Libs.Infrastructure.Base.Interfaces.ISaveChangesDbContext
{
    public Entities.Tag NoGeoLocationTag => field ??= Tags.First(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        _ = modelBuilder.ApplyConfigurationsFromAssembly(GetType().Assembly);
    }

    public override int SaveChanges() => SaveChanges(true);
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        int Retries = 2;

        while (Retries > 0)
        {
            try
            {
                return base.SaveChanges(acceptAllChangesOnSuccess);
            }
            catch (DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteErrorCode == 5)
            {
                Retries--;
            }
        }

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => SaveChangesAsync(true, cancellationToken);
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        int Retries = 2;

        while (Retries > 0)
        {
            try
            {
                return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
            catch (DbUpdateException dbEx) when (dbEx.InnerException is Microsoft.Data.Sqlite.SqliteException se && se.SqliteErrorCode == 5)
            {
                Retries--;
            }
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    // Method Sample:
    //public async Task<Core.Entities.Subscriber?> GetSubscriberWithSubscriptionsAsync(long telegramUserId, CancellationToken cancellationToken)
    //{
    //    return await Subscribers
    //        .Include(x => x.Subscriptions)
    //        .FirstOrDefaultAsync(x => x.TelegramUserId == telegramUserId, cancellationToken);
    //}
}
