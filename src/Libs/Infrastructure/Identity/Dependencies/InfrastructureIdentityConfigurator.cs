using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.Libs.Infrastructure.Identity.Dependencies;

public sealed class InfrastructureIdentityConfigurator : Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.idConnectionString.json", optional: false, reloadOnChange: true);
    }

    protected override void AddMyServices(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder) { }

    public static void AddDbContexts(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string IdentityCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<Data.IdentityCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(IdentityCtxFullFilePath))
                IdentityCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.IdentityCtx));

            dbContextOptionsBuilder = ConfigureIdentityCtxContextOptionsBuilder((DbContextOptionsBuilder<Data.IdentityCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{IdentityCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "A discard has already been declared in the methods")]
    public static DbContextOptionsBuilder<Data.IdentityCtx> ConfigureIdentityCtxContextOptionsBuilder(
        DbContextOptionsBuilder<Data.IdentityCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                Entities.AppRole? admin = await context.Set<Entities.AppRole>().FirstOrDefaultAsync(r => r.Name == "Admin", cancellationToken);
                if (admin is null)
                {
                    context.Set<Entities.AppRole>().Add(new Entities.AppRole { Name = "Admin" });
                    await context.SaveChangesAsync(cancellationToken);
                }
            })
            .UseSeeding(static (context, _) =>
            {
                Entities.AppRole? admin = context.Set<Entities.AppRole>().FirstOrDefault(r => r.Name == "Admin");
                if (admin is null)
                {
                    context.Set<Entities.AppRole>().Add(new Entities.AppRole { Name = "Admin" });
                    context.SaveChanges();
                }
            })
            ;

        return dbContextOptionsBuilder;
    }
}
