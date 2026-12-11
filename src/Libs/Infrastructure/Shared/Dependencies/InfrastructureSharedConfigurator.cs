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
        string DbCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<Data.DbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(DbCtxFullFilePath))
                DbCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.DbCtx));

            _ = dbContextOptionsBuilder
                .ConfigureDebugOptions()
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{DbCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }
}
