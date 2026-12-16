using Microsoft.Extensions.Logging;
using Seedysoft.Libs.Core.Extensions;
using System.Net.Http.Json;

namespace Seedysoft.Libs.Travel.Services;

internal class NominatimService(HttpClient httpClient, ILogger<NominatimService> logger) :
    Interfaces.IGeocodingService,
    Interfaces.IReverseService
{
    private static DateTime? latest = null;
    private static async Task WaitBetweenServiceCallsAsync(CancellationToken cancellationToken)
    {
        if (latest.HasValue)
        {
            while (latest.Value.AddSeconds(2) > DateTime.UtcNow)
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        latest = DateTime.UtcNow;
    }

    public async Task<IReadOnlyList<ViewModels.Place>> GeocodeAsync(
        string textToFind,
        CancellationToken cancellationToken)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(textToFind))
                return [];

            await WaitBetweenServiceCallsAsync(cancellationToken);

            HttpRequestMessage httpRequestMessage = new()
            {
                Method = HttpMethod.Get,
                RequestUri = new Uri($"https://nominatim.openstreetmap.org/search?q={textToFind}&format=json&featureType=settlement"),
            };

            HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken);
            if (httpResponseMessage.IsSuccessStatusCode)
            {
                ResponseObject[]? body = await httpResponseMessage.Content.ReadFromJsonAsync<ResponseObject[]>(cancellationToken);

                return [.. body?
                    .Where(p => !string.IsNullOrWhiteSpace(p.DisplayName))
                    .Where(p => p.Latitude != 0 && p.Longitude != 0)
                    .Select(p => new ViewModels.Place(p.DisplayName!, new Core.Models.Location(p.Latitude, p.Longitude))) ?? []
                    ];
            }
            else
            {
                if (logger.IsEnabled(LogLevel.Warning))
                    logger.LogWarning(nameof(NominatimService) + "." + nameof(GeocodeAsync) + ": {StatusCode} {ReasonPhrase}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase);
            }
        }
        catch (Exception e) when (e is OperationCanceledException || e.InnerException is OperationCanceledException) { throw; }
        catch (Exception e) when (logger.LogAndHandle(e, "Unexpected error")) { }

        return [];
    }

    // https://nominatim.openstreetmap.org/reverse?lat={Lat}&lon={Lon}&format={For}&addressdetails={Add}&extratags={Ext}&namedetails={Nam}&entrances={Ent}&zoom={Zoo}&layer={Lay}
    public async Task<string[]> ReverseAsync(
        Core.Models.Location location,
        CancellationToken cancellationToken)
    {
        try
        {
            //if (Core.Models.Location.IsEmpty(location))
            //    return [];

            await WaitBetweenServiceCallsAsync(cancellationToken);

            HttpRequestMessage httpRequestMessage = new()
            {
                Method = HttpMethod.Get,
                RequestUri = new Uri(string.Format(
                    Core.Constants.Globalization.NumberFormatInfoInvariant,
                    "https://nominatim.openstreetmap.org/reverse?lat={0}&lon={1}&format=json&addressdetails=1",
                    location.Latitude,
                    location.Longitude)),
            };

            HttpResponseMessage httpResponseMessage = await httpClient.SendAsync(httpRequestMessage, cancellationToken);
            if (httpResponseMessage.IsSuccessStatusCode)
            {
                ResponseObject? body = await httpResponseMessage.Content.ReadFromJsonAsync<ResponseObject>(cancellationToken);

                if (body is not null)
                {
                    if (body.Address is null)
                        return body.DisplayName.Split(',', StringSplitOptions.RemoveEmptyEntries);

                    List<string> addresses = [];
                    if (!string.IsNullOrWhiteSpace(body.Address.Country))
                        addresses.Add(body.Address.Country);
                    if (!string.IsNullOrWhiteSpace(body.Address.Province))
                        addresses.Add(body.Address.Province);
                    if (!string.IsNullOrWhiteSpace(body.Address.City))
                        addresses.Add(body.Address.City);
                    if (!string.IsNullOrWhiteSpace(body.Address.State))
                        addresses.Add(body.Address.State);
                    if (!string.IsNullOrWhiteSpace(body.Address.Suburb))
                        addresses.Add(body.Address.Suburb);
                    if (!string.IsNullOrWhiteSpace(body.Address.Road))
                        addresses.Add(body.Address.Road);

                    return [.. addresses.Distinct()];
                }
            }
            else
            {
                if (logger.IsEnabled(LogLevel.Warning))
                    logger.LogWarning(nameof(NominatimService) + ": " + nameof(ReverseAsync) + ": {StatusCode} {ReasonPhrase}", httpResponseMessage.StatusCode, httpResponseMessage.ReasonPhrase);
            }
        }
        catch (Exception e) when (e is OperationCanceledException || e.InnerException is OperationCanceledException) { throw; }
        catch (Exception e) when (logger.LogAndHandle(e, "Unexpected error")) { }

        return [];
    }

    internal record ResponseObject
    {
        [J("place_id")] public long PlaceId { get; init; }
        [J("licence")] public string? Licence { get; init; }
        [J("osm_type")] public string? OsmType { get; init; }
        [J("osm_id")] public long OsmId { get; init; }
        [J("lat"), G(H.AllowReadingFromString)] public required double Latitude { get; init; }
        [J("lon"), G(H.AllowReadingFromString)] public required double Longitude { get; init; }
        [J("class")] public string? Class { get; init; }
        [J("type")] public string? Type { get; init; }
        [J("place_rank")] public int PlaceRank { get; init; }
        [J("importance")] public double Importance { get; init; }
        [J("addresstype")] public string? AddressType { get; init; }
        [J("name")] public required string Name { get; init; }
        [J("display_name")] public required string DisplayName { get; init; }
        [J("address")] public ViewModels.Address? Address { get; init; }
        [J("boundingbox")] public string[]? BoundingBox { get; init; }
    }
}
