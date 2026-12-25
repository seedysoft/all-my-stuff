#if DEBUG
using Microsoft.Extensions.DependencyInjection;

namespace Seedysoft.Libs.Infrastructure.Identity.Data;

public class IdDbCtxDesignTimeDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<IdDbCtx>
{
    public IdDbCtx CreateDbContext(string[] args)
    {
        Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<IdDbCtx> optionsBuilder
            = Base.Dependencies.InfrastructureBaseConfigurator.ConfigureDb<IdDbCtx>(null, "./databases/id.sqlite3");

        // Configure identity schema version
        _ = optionsBuilder.UseApplicationServiceProvider(new ServiceCollection()
            .Configure<Microsoft.AspNetCore.Identity.IdentityOptions>(static options => options.Stores.SchemaVersion = Microsoft.AspNetCore.Identity.IdentitySchemaVersions.Version3)
            .BuildServiceProvider());

        return new IdDbCtx(optionsBuilder.Options);
    }
}
#endif
