using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.DbContexts;

public partial class PhotoCtx : Libs.Infrastructure.DbContexts.DbContextBase
{
    private PhotoCtx() : base() { }
    public PhotoCtx(DbContextOptions<PhotoCtx> options) : base(options) { }

    public DbSet<Entities.Photo> Photos { get; set; } = default!;

    public IQueryable<Entities.Photo> PhotosWithTags => Photos.Include(static x => x.Tags);

    public DbSet<Entities.Tag> Tags { get; set; } = default!;
}
