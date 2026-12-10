using Microsoft.AspNetCore.RateLimiting;
using MudBlazor.Services;

namespace Seedysoft.BlazorWebApp.Server.Dependencies;

public sealed class BlazorWebAppServerConfigurator : Libs.Core.Dependencies.ConfiguratorBase
{
    protected override void AddJsonFiles(IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(BlazorWebApp)}.{nameof(Server)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(BlazorWebApp)}.{nameof(Server)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true);
    }

    protected override void AddMyServices(IHostApplicationBuilder hostApplicationBuilder)
    {
        Settings.BlazorWebAppServerSettings BlazorWebAppServerSettings = hostApplicationBuilder.Configuration
            .GetSection(nameof(Settings.BlazorWebAppServerSettings)).Get<Settings.BlazorWebAppServerSettings>()!;

        // Uncomment if needed outside here
        // hostApplicationBuilder.Services.TryAddSingleton(BlazorWebAppServerSettings);

        if (BlazorWebAppServerSettings.UseOutbox)
            _ = hostApplicationBuilder.Services.AddHostedService<Outbox.Lib.Services.OutboxCronBackgroundService>();

        if (BlazorWebAppServerSettings.UsePhoto)
            _ = hostApplicationBuilder.Services.AddHostedService<Photo.Lib.Services.PhotoCronBackgroundService>();

        if (BlazorWebAppServerSettings.UsePvpc)
            _ = hostApplicationBuilder.Services.AddHostedService<Pvpc.Lib.Services.PvpcCronBackgroundService>();

        if (BlazorWebAppServerSettings.UseTelegram)
            _ = hostApplicationBuilder.Services.AddHostedService<Libs.TelegramBot.Services.TelegramHostedService>();

        if (BlazorWebAppServerSettings.UseTuyaManager)
            _ = hostApplicationBuilder.Services.AddHostedService<Pvpc.Lib.Services.TuyaManagerCronBackgroundService>();

        if (BlazorWebAppServerSettings.UseUpdater)
            _ = hostApplicationBuilder.Services.AddHostedService<Libs.Update.Services.UpdaterCronBackgroundService>();

        if (BlazorWebAppServerSettings.UseWebComparer)
            _ = hostApplicationBuilder.Services.AddHostedService<WebComparer.Lib.Services.WebComparerCronBackgroundService>();

        // Add services to the container.
        _ = hostApplicationBuilder.Services
            .AddRazorComponents(opts => opts.DetailedErrors = hostApplicationBuilder.Environment.IsDevelopment())
            .AddInteractiveServerComponents(opts => opts.DetailedErrors = hostApplicationBuilder.Environment.IsDevelopment())
            .AddInteractiveWebAssemblyComponents()
        ;

        _ = hostApplicationBuilder.Services
            .AddSystemd()

            .AddMudServices()

            .AddHttpClient() // Needed for server rendering
        ;

        _ = hostApplicationBuilder.Services.AddRateLimiter(options =>
        {
            _ = options.AddFixedWindowLimiter("fixed", opt =>
            {
                opt.PermitLimit = 5; // Máximo 5 peticiones
                opt.Window = TimeSpan.FromSeconds(10); // En un intervalo de 10 segundos
                opt.QueueLimit = 2; // Permite encolar hasta 2 peticiones adicionales
            });
        });
    }
}
