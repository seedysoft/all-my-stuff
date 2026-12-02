using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Extensions;

namespace Seedysoft.Libs.Infrastructure.Tests;

public abstract class InfrastructureTestBase
{
    protected Microsoft.Extensions.Hosting.HostApplicationBuilder AppBuilder { get; } = new();

    protected Microsoft.Data.Sqlite.SqliteConnection Connection { get; } = new("Filename=:memory:");

    protected CancellationTokenSource CancellationTokenSource { get; private set; } = default!;

    protected static ServiceProvider ServiceProvider { get; private set; } = default!;

    [Before(Class)]
    public static void SetupClass()
    {
        string NewEnvironment =
#if DEBUG
            "Development"
#else
            "Production"
#endif
;
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", NewEnvironment, EnvironmentVariableTarget.Process);
        Environment.SetEnvironmentVariable("DOTNET_ENVIRONMENT", NewEnvironment, EnvironmentVariableTarget.Process);
    }

    [After(Class)]
    public static void CleanupClass() => ServiceProvider?.Dispose();

    [Before(Test)]
    public virtual void SetupTest()
    {
        CancellationTokenSource = new CancellationTokenSource();

        Connection.Open();

        _ = AppBuilder.AddAllMyDependencies();

        _ = AppBuilder.Services.AddDbContext<DbContexts.DbCtx>(static dbContextOptionsBuilder =>
        {
            dbContextOptionsBuilder = Dependencies.InfrastructureConfigurator.ConfigureDbCtxContextOptionsBuilder((DbContextOptionsBuilder<DbContexts.DbCtx>)dbContextOptionsBuilder)
                .UseSqlite("Filename=:memory:");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();

        ServiceProvider = AppBuilder.Services.BuildServiceProvider();
    }

    [After(Test)]
    public virtual void CleanupTest()
    {
        CancellationTokenSource?.Dispose();

        Connection?.Dispose();
    }
}
