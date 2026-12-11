#if DEBUG
namespace Seedysoft.Libs.Infrastructure.Shared.Data;

public class DbCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<DbCtx>
{
    public DbCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<DbCtx> optionsBuilder
            = Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<DbCtx>(null, "./databases/db.sqlite3");

        return new DbCtx(optionsBuilder.Options);
    }
}
#endif
