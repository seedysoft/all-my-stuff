#if DEBUG
namespace Seedysoft.Photo.Lib.Data;

public class PhotoCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<PhotoCtx>
{
    public PhotoCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<PhotoCtx> dbContextOptionsBuilder
            = Libs.Infrastructure.Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<PhotoCtx>(null, "./databases/photo.sqlite3");

        return new PhotoCtx(dbContextOptionsBuilder.Options);
    }
}
#endif
