using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Seedysoft.GasPrices.Lib.Dependencies;

public sealed class GasPricesConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        string CurrentEnvironmentName = hostApplicationBuilder.Environment.EnvironmentName;

        _ = hostApplicationBuilder.Configuration
            .AddJsonFile($"appsettings.{nameof(Settings.GasPricesSettings)}.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{nameof(Settings.GasPricesSettings)}.{CurrentEnvironmentName}.json", optional: false, reloadOnChange: true)
        ;

        hostApplicationBuilder.Services.TryAddSingleton<Services.GasPricesService>();

        Libs.Infrastructure.Identity.Dependencies.InfrastructureIdentityConfigurator.AddMyDependencies(hostApplicationBuilder);
        Libs.Infrastructure.Shared.Dependencies.InfrastructureSharedConfigurator.AddMyDependencies(hostApplicationBuilder);

        IHttpClientBuilder httpClientBuilder = hostApplicationBuilder.Services.AddHttpClient(nameof(GasPrices),
            client =>
            {
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.ParseAdd("application/json, text/plain, */*");
                client.DefaultRequestHeaders.AcceptEncoding.Clear();
                client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip, deflate, br");
                client.DefaultRequestHeaders.AcceptCharset.Add(new System.Net.Http.Headers.StringWithQualityHeaderValue("iso-8859-1"));
                client.DefaultRequestHeaders.Connection.Clear();
                client.DefaultRequestHeaders.Connection.ParseAdd("keep-alive");
                client.DefaultRequestHeaders.UserAgent.Clear();
                client.DefaultRequestHeaders.UserAgent.ParseAdd($"{nameof(GasPrices)}/1.0 (Windows 10; Contact: seedysoft@gmail.com)");
            })

            .ConfigurePrimaryHttpMessageHandler(static () =>
            {
                return new HttpClientHandler()
                {
                    AutomaticDecompression = System.Net.DecompressionMethods.All,
                    AllowAutoRedirect = true,
                    ClientCertificateOptions = ClientCertificateOption.Automatic,
                    PreAuthenticate = true,
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
                    SslProtocols = System.Security.Authentication.SslProtocols.None,
                };
            });
    }
}
