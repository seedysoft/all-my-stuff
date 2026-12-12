using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.Data;

public partial class PhotoDbCtx : DbContext
{
    private PhotoDbCtx() => ChangeTracker?.LazyLoadingEnabled = false;
    public PhotoDbCtx(DbContextOptions<PhotoDbCtx> options) : base(options) => ChangeTracker?.LazyLoadingEnabled = false;

    public virtual DbSet<Entities. Photo> Photos { get; set; }

    public virtual DbSet<Entities.Tag> Tags { get; set; }
}
