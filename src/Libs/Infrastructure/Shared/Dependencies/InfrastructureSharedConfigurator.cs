using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.Libs.Infrastructure.Shared.Dependencies;

public sealed class InfrastructureSharedConfigurator : Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.dbConnectionString.json", optional: false, reloadOnChange: true);
    }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder) { }

    public static void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string SharedDbCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<Data.SharedDbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(SharedDbCtxFullFilePath))
                SharedDbCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.SharedDbCtx));

            _ = dbContextOptionsBuilder
                .ConfigureDebugOptions()
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{SharedDbCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }
}
