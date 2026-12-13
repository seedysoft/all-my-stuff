using MudBlazor.Services;

namespace Seedysoft.BlazorWebApp.Client;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = Microsoft.AspNetCore.Components.WebAssembly.Hosting.WebAssemblyHostBuilder.CreateDefault(args);
        _ = builder.Services.AddMudServices();

        _ = builder.Services.AddAuthorizationCore();
        _ = builder.Services.AddCascadingAuthenticationState();
        _ = builder.Services.AddAuthenticationStateDeserialization();

        await builder.Build().RunAsync();

    }
}
