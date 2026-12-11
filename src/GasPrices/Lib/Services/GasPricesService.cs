using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.GasPrices.Lib.Extensions;
using Seedysoft.Libs.Core.Extensions;

namespace Seedysoft.GasPrices.Lib.Services;

public sealed class GasPricesService
{
    public Settings.GasPricesSettings GasPricesSettings { get; init; }

    //private readonly IHttpClientFactory httpClientFactory;

    private readonly ILogger<GasPricesService> Logger;

    private static Models.Minetur.Body MineturResponse = new();

    public GasPricesService(IServiceProvider serviceProvider)
    {
        GasPricesSettings = serviceProvider.GetRequiredService<IConfiguration>()
            .GetSection(nameof(Settings.GasPricesSettings))
            .Get<Settings.GasPricesSettings>()!;

        //httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

        Logger = serviceProvider.GetRequiredService<ILogger<GasPricesService>>();

        _ = Task.Run(async () => { _ = await LoadGasStationsAsync(); });
    }

    public async Task<ViewModels.GasStationModel?> GetGasStationAsync(Libs.Core.Models.Location latLng)
    {
        return await LoadGasStationsAsync() && MineturResponse.EstacionesTerrestres is not null && MineturResponse.EstacionesTerrestres.Length > 0
            ? MineturResponse.EstacionesTerrestres.FirstOrDefault(x => latLng.Equals(x.LatLng)).ToGasStationModel()
            : null;
    }

    public async Task<IReadOnlyList<ViewModels.GasStationModel>> GetNearGasStationsAsync(Libs.Travel.Models.Bounds bounds)
    {
        return await LoadGasStationsAsync() && MineturResponse.EstacionesTerrestres is not null && MineturResponse.EstacionesTerrestres.Length > 0
            ? [.. MineturResponse.EstacionesTerrestres.Where(x => bounds.IsInside(x.LatLng)).Select(x => x.ToGasStationModel()!) ?? []]
            : [];
    }

    /// <summary>
    /// Obtain Gas Stations with Prices from Minetur
    /// </summary>
    /// <returns><c>true</c> if MineturResponse is not null or <c>false</c> otherwise.</returns>
    private async Task<bool> LoadGasStationsAsync()
    {
        if (MineturResponse.DateTimeOffset < DateTimeOffset.Now.AddMinutes(-35))
        {
            try
            {
                System.Diagnostics.Process process = new()
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "curl",
                        Arguments = GasPricesSettings.Minetur.Urls.GetUri().AbsoluteUri,
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    }
                };

                System.Text.StringBuilder outputBuilder = new();
                process.OutputDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        _ = outputBuilder.AppendLine(e.Data);
                };

                _ = process.Start();
                process.BeginOutputReadLine(); // Start async read
                process.WaitForExit();

                MineturResponse = outputBuilder.ToString().FromJson<Models.Minetur.Body>();
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { MineturResponse = new(); }
        }

        return MineturResponse.EstacionesTerrestres.Length > 0;
    }
}
