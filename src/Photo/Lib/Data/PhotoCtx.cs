using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.Data;

public sealed partial class PhotoCtx : DbContext
{
    private PhotoCtx() : base() { }
    public PhotoCtx(DbContextOptions<PhotoCtx> options) : base(options) { }

    public DbSet<Entities.Photo> Photos { get; set; } = default!;

    public IQueryable<Entities.Photo> PhotosWithTags => Photos.Include(static x => x.Tags);

    public DbSet<Entities.Tag> Tags { get; set; } = default!;
}
