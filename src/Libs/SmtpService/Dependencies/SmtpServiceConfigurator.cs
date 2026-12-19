using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.Libs.SmtpService.Dependencies;

public sealed class SmtpServiceConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.SmtpServiceSettings)}.json", optional: false, reloadOnChange: true);

        hostApplicationBuilder.Services.TryAddTransient<Services.SmtpService>();
    }
}
