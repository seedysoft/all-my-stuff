using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Seedysoft.Libs.MapRazorClassLibrary.Dependencies;

public sealed class MapRazorClassLibraryConfigurator
{
    public static void AddMyDependencies(Microsoft.Extensions.Hosting.IHostApplicationBuilder hostApplicationBuilder)
    {
        GasPrices.Lib.Dependencies.GasPricesConfigurator.AddMyDependencies(hostApplicationBuilder);

        _ = hostApplicationBuilder.Services.Configure<System.Text.Json.JsonSerializerOptions>(static jsonSerializerOptions
            => jsonSerializerOptions.Converters.Add(new OneOf.Serialization.SystemTextJson.OneOfJsonConverter()));

        _ = hostApplicationBuilder.Services
            .AddMudServices();
    }
}
