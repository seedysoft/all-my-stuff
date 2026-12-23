using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Client.Pages;

// TODO                 Add button to switch between Origin and Destination
// TODO                 Add button for obtain current location

public partial class TravelSearch : IDisposable
{
    [Inject] private ILogger<TravelSearch> Logger { get; set; } = default!;
    [Inject] private Libs.Travel.Interfaces.IGeocodingService GeocodingService { get; set; } = default!;

    private Libs.MapRazorClassLibrary.MapComponent TravelMap { get; set; } = default!;
    private Libs.Travel.ViewModels.TravelQueryModel PageQueryModel { get; set; }
        = Libs.Travel.ViewModels.TravelQueryModel.CreateDefault();
    private string _originText = string.Empty;
    private string _destinationText = string.Empty;
    private string? _placeSearchError;
    private string? _routeMessage;
    private List<Libs.Travel.ViewModels.Place> _originSuggestions = [];
    private List<Libs.Travel.ViewModels.Place> _destinationSuggestions = [];
    private CancellationTokenSource? _originSearchCancellation;
    private CancellationTokenSource? _destinationSearchCancellation;

    protected override void OnInitialized()
    {
        _originText = PageQueryModel.Orig.Address;
        _destinationText = PageQueryModel.Dest.Address;
    }

    private async Task OnPlaceInputAsync(ChangeEventArgs args, bool isOrigin)
    {
        string searchText = args.Value?.ToString() ?? string.Empty;
        if (isOrigin)
        {
            PageQueryModel.Orig = Libs.Travel.ViewModels.Place.Empty;
            _originText = searchText;
            _originSuggestions = [];
            _originSearchCancellation?.Cancel();
            _originSearchCancellation?.Dispose();
            _originSearchCancellation = new CancellationTokenSource();
        }
        else
        {
            PageQueryModel.Dest = Libs.Travel.ViewModels.Place.Empty;
            _destinationText = searchText;
            _destinationSuggestions = [];
            _destinationSearchCancellation?.Cancel();
            _destinationSearchCancellation?.Dispose();
            _destinationSearchCancellation = new CancellationTokenSource();
        }

        _placeSearchError = null;
        CancellationTokenSource searchCancellation = isOrigin ? _originSearchCancellation! : _destinationSearchCancellation!;
        if (searchText.Trim().Length < 3)
            return;

        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(750), searchCancellation.Token);
            List<Libs.Travel.ViewModels.Place> places = [.. await GeocodingService.GeocodeAsync(searchText, searchCancellation.Token) ?? []];
            if (isOrigin)
                _originSuggestions = [.. places.Take(8)];
            else
                _destinationSuggestions = [.. places.Take(8)];
        }
        catch (OperationCanceledException) when (searchCancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Unable to search for places.");
            _placeSearchError = "Places could not be loaded. Please try again.";
        }
    }

    private void SelectPlace(Libs.Travel.ViewModels.Place place, bool isOrigin)
    {
        if (isOrigin)
        {
            PageQueryModel.Orig = place;
            _originText = place.Address;
            _originSuggestions = [];
            _originSearchCancellation?.Cancel();
        }
        else
        {
            PageQueryModel.Dest = place;
            _destinationText = place.Address;
            _destinationSuggestions = [];
            _destinationSearchCancellation?.Cancel();
        }
    }

    private async Task SearchRoutesAsync() => _routeMessage = await TravelMap.LoadRoutesAsync(default);

    public void Dispose()
    {
        _originSearchCancellation?.Cancel();
        _originSearchCancellation?.Dispose();
        _destinationSearchCancellation?.Cancel();
        _destinationSearchCancellation?.Dispose();

        GC.SuppressFinalize(this);
    }
}
