using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.Data;

public sealed partial class SharedDbCtx : DbContext
{
    private SharedDbCtx() : base() => ChangeTracker?.LazyLoadingEnabled = false;
    public SharedDbCtx(DbContextOptions<SharedDbCtx> options) : base(options) => ChangeTracker?.LazyLoadingEnabled = false;

    public DbSet<Entities.Outbox> Outbox { get; set; } = default!;

    public DbSet<Entities.Pvpc> Pvpcs { get; set; } = default!;

    public DbSet<Entities.Subscriber> Subscribers { get; set; } = default!;
    public DbSet<Entities.Subscription> Subscriptions { get; set; } = default!;

    public DbSet<Entities.TuyaDevice> TuyaDevices { get; set; } = default!;

    public DbSet<Entities.WebData> WebDatas { get; set; } = default!;
}
