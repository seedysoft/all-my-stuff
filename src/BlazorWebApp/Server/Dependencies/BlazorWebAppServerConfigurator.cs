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
    }
}
