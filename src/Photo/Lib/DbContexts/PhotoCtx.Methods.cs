namespace Seedysoft.Photo.Lib.DbContexts;

public partial class PhotoCtx
{
    public Entities.Tag NoGeoLocationTag
    {
        get
        {
            field ??= Tags.First(static x => x.TagGuid == Entities.Tag.NoGeoLocation.TagGuid);

            return field;
        }
    }

    //public async Task<Core.Entities.Subscriber?> GetSubscriberWithSubscriptionsAsync(long telegramUserId, CancellationToken cancellationToken)
    //{
    //    return await Subscribers
    //        .Include(x => x.Subscriptions)
    //        .FirstOrDefaultAsync(x => x.TelegramUserId == telegramUserId, cancellationToken);
    //}
}
