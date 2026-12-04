using MudBlazor;
using System.Text.Json;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoTags
{
    private bool _isLoading = true;
    private string? _loadError;
    private string _searchText = string.Empty;

    private List<PhotoTagSummary> Tags { get; set; } = [];
    private List<PhotoTagSummary> FilteredTags => [.. Tags.Where(tag => tag.Text.Contains(_searchText, StringComparison.OrdinalIgnoreCase))];

    protected override Task OnInitializedAsync() => LoadTagsAsync();

    private async Task LoadTagsAsync()
    {
        _isLoading = true;
        _loadError = null;

        try
        {
            Tags = await Http.GetFromJsonAsync<List<PhotoTagSummary>>(new Uri(new Uri(Navigation.BaseUri), "get-photo-tags"))
                ?? throw new JsonException("The photo tags response was empty.");
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            Logger.LogError(exception, "Unable to load photo tags.");
            _loadError = "Photo tags could not be loaded. Please try again.";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private sealed record PhotoTagSummary(string Text, int PhotoCount);
}
