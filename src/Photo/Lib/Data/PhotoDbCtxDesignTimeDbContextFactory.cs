#if DEBUG
namespace Seedysoft.Photo.Lib.Data;

public class PhotoDbCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<PhotoDbCtx>
{
    public PhotoDbCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<PhotoDbCtx> dbContextOptionsBuilder
            = Libs.Infrastructure.Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<PhotoDbCtx>(null, "./databases/photo.sqlite3");

        return new PhotoDbCtx(dbContextOptionsBuilder.Options);
    }
}
#endif
