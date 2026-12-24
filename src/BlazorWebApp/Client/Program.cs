using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace Seedysoft.BlazorWebApp.Client;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);

        _ = builder.Services.AddScoped(_ => new HttpClient
        {
            BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
        });

        _ = builder.Services.AddAuthorizationCore();
        _ = builder.Services.AddCascadingAuthenticationState();
        _ = builder.Services.AddAuthenticationStateDeserialization();

        await builder.Build().RunAsync();
    }
}
