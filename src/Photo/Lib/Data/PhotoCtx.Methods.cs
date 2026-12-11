using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.Data;

public partial class PhotoCtx : DbContext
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
