using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.Libs.Infrastructure.Shared.Dependencies;

public sealed class InfrastructureSharedConfigurator
{
    private static string SharedDbCtxFullFilePath = default!;

    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.dbConnectionString.json", optional: false, reloadOnChange: true);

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
