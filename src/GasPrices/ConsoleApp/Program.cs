using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Core.Extensions;
using Seedysoft.Libs.Infrastructure.Base.Extensions;

namespace Seedysoft.GasPrices.ConsoleApp;

public sealed class Program : Libs.Infrastructure.Base.ProgramBase
{
    [STAThread]
    public static async Task Main(string[] args)
    {
        Microsoft.Extensions.Hosting.HostApplicationBuilder hostBuilder = CreateHostBuilder(args);

        _ = hostBuilder.AddAllMyDependencies();
        Libs.Infrastructure.Shared.Dependencies.InfrastructureSharedConfigurator.AddDbContexts(hostBuilder);

        Microsoft.Extensions.Hosting.IHost host = hostBuilder.Build();

        ILogger<Program> Logger = host.Services.GetRequiredService<ILogger<Program>>();

        string AppName = host.Services.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>().ApplicationName;

        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("Called {ApplicationName} version {Version}", AppName, System.Reflection.Assembly.GetExecutingAssembly().GetName().Version);

        try
        {
            //System.Collections.IDictionary? EnvVariables = Environment.GetEnvironmentVariables();
            //foreach (object? item in EnvVariables.Keys)
            //    Logger.LogDebug($"{item}: {EnvVariables[item]}");
            //IEnumerable<KeyValuePair<string, string?>> Config = host.Services.GetRequiredService<IConfiguration>().AsEnumerable();
            //foreach (KeyValuePair<string, string?> item in Config)
            //    Logger.LogDebug($"{item.Key}: {item.Value ?? "<<NULL>>"}");

            // Migrate and seed the database during startup. Must be synchronous.
            using (IServiceScope serviceScope = host.Services.CreateScope())
            {
                serviceScope.ServiceProvider.GetRequiredService<Libs.Infrastructure.Identity.Data.IdDbCtx>().Database.Migrate();
                serviceScope.ServiceProvider.GetRequiredService<Libs.Infrastructure.Shared.Data.SharedDbCtx>().Database.Migrate();
            }

            Console.WriteLine("Awaiting debugger connection...");

            while (!System.Diagnostics.Debugger.IsAttached)
                await Task.Delay(TimeSpan.FromSeconds(1));

            Console.WriteLine("...debugger connected!");

            using CancellationTokenSource CancelTokenSource = new();
            {
                Lib.Services.GasPricesService gasPricesService = host.Services.GetRequiredService<Lib.Services.GasPricesService>();
                Libs.Travel.Models.Bounds bounds = new(
                    new Libs.Core.Models.Location(Libs.Travel.Constants.Earth.Burgos.Latitude, Libs.Travel.Constants.Earth.Burgos.Longitude),
                    new Libs.Core.Models.Location(Libs.Travel.Constants.Earth.Brazuelo.Latitude, Libs.Travel.Constants.Earth.Brazuelo.Longitude));

                //IReadOnlyList<ViewModels.GasStationModel> Result =
                //    await gasPricesService.GetNearGasStationsAsync(
                //        bounds: bounds,
                //        maxDistanceInKm: 10,
                //        cancellationToken: CancelTokenSource.Token);

                await Task.Delay(TimeSpan.FromMinutes(3));
            }

            if (Logger.IsEnabled(LogLevel.Information))
                Logger.LogInformation("End {ApplicationName}", AppName);
        }
        catch (TaskCanceledException) { /* ignored */ }
        catch (Exception e) { _ = Logger.LogAndHandle(e, "Unexpected Error"); }
        finally { await Task.CompletedTask; }

        if (System.Diagnostics.Debugger.IsAttached)
        {
            Console.WriteLine("Press Intro to exit");
            _ = Console.ReadLine();
        }

        Environment.Exit(0);
    }
}
