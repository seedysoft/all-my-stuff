using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public sealed partial class IdentityCtx : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<Entities.AppUser, Entities.AppRole, Guid>
{
    private IdentityCtx() : base() => ChangeTracker?.LazyLoadingEnabled = false;
    public IdentityCtx(DbContextOptions options) : base(options) => ChangeTracker?.LazyLoadingEnabled = false;
}
