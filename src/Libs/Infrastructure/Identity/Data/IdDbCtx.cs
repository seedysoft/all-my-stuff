using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public sealed partial class IdDbCtx : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<Entities.AppUser, Entities.AppRole, Guid>
{
    private IdDbCtx() : base() => ChangeTracker?.LazyLoadingEnabled = false;
    public IdDbCtx(DbContextOptions<IdDbCtx> options) : base(options) => ChangeTracker?.LazyLoadingEnabled = false;
}
