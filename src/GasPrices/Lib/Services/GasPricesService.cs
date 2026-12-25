using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Seedysoft.GasPrices.Lib.Extensions;
using Seedysoft.Libs.Core.Extensions;

namespace Seedysoft.GasPrices.Lib.Services;

public sealed class GasPricesService
{
    public Settings.GasPricesSettings GasPricesSettings { get; init; }

    private readonly IHttpClientFactory httpClientFactory;

    private readonly ILogger<GasPricesService> Logger;

    private static Models.Minetur.Body MineturResponse = new();

    public GasPricesService(IServiceProvider serviceProvider)
    {
        GasPricesSettings = serviceProvider.GetRequiredService<IConfiguration>()
            .GetSection(nameof(Settings.GasPricesSettings))
            .Get<Settings.GasPricesSettings>()!;

        httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();

        Logger = serviceProvider.GetRequiredService<ILogger<GasPricesService>>();

        _ = Task.Run(async () => { _ = LoadGasStationsAsync(CancellationToken.None); });
    }

    public async Task<ViewModels.GasStationModel?> GetGasStationAsync(Libs.Core.Models.Location latLng, CancellationToken cancellationToken)
    {
        return await LoadGasStationsAsync(cancellationToken) && MineturResponse.EstacionesTerrestres is not null && MineturResponse.EstacionesTerrestres.Length > 0
            ? MineturResponse.EstacionesTerrestres.FirstOrDefault(x => latLng.Equals(x.LatLng)).ToGasStationModel()
            : null;
    }

    public async Task<IReadOnlyList<ViewModels.GasStationModel>> GetNearGasStationsAsync(
        Libs.Travel.Models.Bounds bounds,
        IEnumerable<Constants.ProductoPetroliferoId> productoPetroliferoIds,
        CancellationToken cancellationToken)
    {
        if (await LoadGasStationsAsync(cancellationToken) && MineturResponse.EstacionesTerrestres is not null && MineturResponse.EstacionesTerrestres.Length > 0)
        {
            IEnumerable<Models.Minetur.EstacionTerrestre> estacionTerrestres = MineturResponse.EstacionesTerrestres
                .Where(x => productoPetroliferoIds.Any(y => x.GetProdById(y).HasValue))
                .Where(x => bounds.IsInside(x.LatLng));

            return [.. estacionTerrestres.Select(x => x.ToGasStationModel()!) ?? []];
        }
        else
        {
            return [];
        }
    }

    /// <summary>
    /// Obtain Gas Stations with Prices from Minetur
    /// </summary>
    /// <returns><c>true</c> if MineturResponse is not null or <c>false</c> otherwise.</returns>
    private async Task<bool> LoadGasStationsAsync(CancellationToken cancellationToken)
    {
        if (MineturResponse.DateTimeOffset < DateTimeOffset.Now.AddMinutes(-35))
        {
            try
            {
                //FillWithCurl();
                await FillWithHttpClientAsync(cancellationToken);
            }
            catch (Exception e) when (Logger.LogAndHandle(e, "Unexpected error")) { MineturResponse = new(); }
        }

        return MineturResponse.EstacionesTerrestres.Length > 0;
    }

    private void FillWithCurl()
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

    private async Task FillWithHttpClientAsync(CancellationToken cancellationToken)
    {
        HttpClient httpClient = httpClientFactory.CreateClient(nameof(GasPrices));

        HttpRequestMessage httpRequestMessage = new()
        {
            Method = HttpMethod.Get,
            RequestUri = GasPricesSettings.Minetur.Urls.GetUri(),
        };

        HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken);
        if (httpResponseMessage.IsSuccessStatusCode)
        {
            MineturResponse = await httpResponseMessage.Content.ReadFromJsonAsync<Models.Minetur.Body>(cancellationToken);
        }
        else
        {
            MineturResponse = new();

            if (Logger.IsEnabled(LogLevel.Warning))
                Logger.LogWarning(nameof(GasPricesService) + "." + nameof(FillWithHttpClientAsync) + ": {StatusCode} {ReasonPhrase}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase);
        }
    }
}
