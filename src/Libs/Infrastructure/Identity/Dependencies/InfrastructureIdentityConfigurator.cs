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
        string IdDbCtxFullFilePath = default!;
        _ = hostApplicationBuilder.Services.AddDbContext<Data.IdDbCtx>(dbContextOptionsBuilder =>
        {
            if (string.IsNullOrEmpty(IdDbCtxFullFilePath))
                IdDbCtxFullFilePath = Base.Dependencies.InfrastructureBaseConfigurator.FindDatabaseFullFilePath(hostApplicationBuilder.Configuration, nameof(Data.IdDbCtx));

            dbContextOptionsBuilder = ConfigureIdDbCtxContextOptionsBuilder((DbContextOptionsBuilder<Data.IdDbCtx>)dbContextOptionsBuilder)
                .UseSqlite($"{Core.Constants.DatabaseStrings.DataSource}{IdDbCtxFullFilePath}");
        },
        ServiceLifetime.Transient,
        ServiceLifetime.Transient);

        SQLitePCL.Batteries.Init();
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0058:Expression value is never used", Justification = "A discard has already been declared in the methods")]
    public static DbContextOptionsBuilder<Data.IdDbCtx> ConfigureIdDbCtxContextOptionsBuilder(
        DbContextOptionsBuilder<Data.IdDbCtx> dbContextOptionsBuilder)
    {
        _ = dbContextOptionsBuilder
            .ConfigureDebugOptions()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning))
            .UseAsyncSeeding(static async (context, _, cancellationToken) =>
            {
                Entities.AppRole? admin = await context.Set<Entities.AppRole>().FirstOrDefaultAsync(static r => r.Id == Entities.AppRole.AdminRole.Id, cancellationToken);
                if (admin is null)
                {
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.AdminRole);
                    await context.SaveChangesAsync(cancellationToken);
                }
            })
            .UseSeeding(static (context, _) =>
            {
                Entities.AppRole? admin = context.Set<Entities.AppRole>().FirstOrDefault(static r => r.Id == Entities.AppRole.AdminRole.Id);
                if (admin is null)
                {
                    context.Set<Entities.AppRole>().Add(Entities.AppRole.AdminRole);
                    context.SaveChanges();
                }
            })
            ;

        return dbContextOptionsBuilder;
    }
}
