#if DEBUG
namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public class IdDbCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<IdDbCtx>
{
    public IdDbCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<IdDbCtx> optionsBuilder
            = Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<IdDbCtx>(null, "./databases/id.sqlite3");

        return new IdDbCtx(optionsBuilder.Options);
    }
}
#endif
