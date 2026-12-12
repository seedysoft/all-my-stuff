#if DEBUG
namespace Seedysoft.Libs.Infrastructure.Shared.Data;

public class SharedDbCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<SharedDbCtx>
{
    public SharedDbCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<SharedDbCtx> optionsBuilder
            = Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<SharedDbCtx>(null, "./databases/db.sqlite3");

        return new SharedDbCtx(optionsBuilder.Options);
    }
}
#endif
