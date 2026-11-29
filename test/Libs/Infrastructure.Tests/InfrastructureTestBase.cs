using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Extensions;

namespace Seedysoft.Libs.Infrastructure.Tests;

public abstract class InfrastructureTestBase
{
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

        Microsoft.Extensions.Hosting.HostApplicationBuilder appBuilder = new();
        _ = appBuilder.AddAllMyDependencies();
        ServiceProvider = appBuilder.Services.BuildServiceProvider();
    }

    [After(Class)]
    public static void CleanupClass() => ServiceProvider?.Dispose();

    [Before(Test)]
    public virtual void SetupTest()
    {
        CancellationTokenSource = new CancellationTokenSource();

        Connection.Open();
    }

    [After(Test)]
    public virtual void CleanupTest()
    {
        CancellationTokenSource?.Dispose();

        Connection?.Dispose();
    }
}
