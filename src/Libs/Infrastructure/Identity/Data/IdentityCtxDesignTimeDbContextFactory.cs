#if DEBUG
namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public class IdentityCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<IdentityCtx>
{
    public IdentityCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<IdentityCtx> optionsBuilder
            = Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<IdentityCtx>(null, "./databases/id.sqlite3");

        return new IdentityCtx(optionsBuilder.Options);
    }
}
#endif
