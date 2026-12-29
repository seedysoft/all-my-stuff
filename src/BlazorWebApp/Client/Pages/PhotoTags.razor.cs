namespace Seedysoft.BlazorWebApp.Client.Pages;

//              TODO: See https://getbootstrap.com/docs/5.3/content/figures/

public partial class PhotoTags
{
    private bool _isLoading = true;
    private string? _loadError;
    private string _searchText = string.Empty;
    private long? _expandedTagId;

    private List<PhotoTagSummary> Tags { get; set; } = [];
    private readonly Dictionary<long, List<PhotoSummary>> _photosByTag = [];
    private readonly HashSet<long> _loadingPhotoTagIds = [];
    private readonly Dictionary<long, string> _photoLoadErrors = [];
    private List<PhotoTagSummary> FilteredTags => [.. Tags.Where(tag => tag.Text.Contains(_searchText, StringComparison.OrdinalIgnoreCase))];

    protected override Task OnInitializedAsync() => LoadTagsAsync();

    private async Task LoadTagsAsync()
    {
        _isLoading = true;
        _loadError = null;

        try
        {
            Tags = await Http.GetFromJsonAsync<List<PhotoTagSummary>>(new Uri(new Uri(Navigation.BaseUri), "get-photo-tags"))
                ?? throw new System.Text.Json.JsonException("The photo tags response was empty.");
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException)
        {
            Logger.LogError(exception, "Unable to load photo tags.");
            _loadError = "Photo tags could not be loaded. Please try again.";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task ToggleTagAsync(PhotoTagSummary tag)
    {
        if (_expandedTagId == tag.TagId)
        {
            _expandedTagId = null;
            return;
        }

        _expandedTagId = tag.TagId;
        if (!_photosByTag.ContainsKey(tag.TagId))
            await LoadPhotosAsync(tag);
    }

    private async Task LoadPhotosAsync(PhotoTagSummary tag)
    {
        _ = _loadingPhotoTagIds.Add(tag.TagId);
        _ = _photoLoadErrors.Remove(tag.TagId);
        StateHasChanged();

        try
        {
            _photosByTag[tag.TagId] = await Http.GetFromJsonAsync<List<PhotoSummary>>(
                new Uri(new Uri(Navigation.BaseUri), $"get-photo-tags/{tag.TagId}/photos"))
                ?? throw new System.Text.Json.JsonException($"The photos response for tag {tag.TagId} was empty.");
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException)
        {
            Logger.LogError(exception, "Unable to load photos for tag {TagId}.", tag.TagId);
            _photoLoadErrors[tag.TagId] = "Photos could not be loaded. Please try again.";
        }
        finally
        {
            _ = _loadingPhotoTagIds.Remove(tag.TagId);
        }
    }

    private string GetPhotoThumbnailUrl(long photoId) => new Uri(new Uri(Navigation.BaseUri), $"get-photo-thumbnail/{photoId}").ToString();

    private sealed record PhotoTagSummary(long TagId, string Text, int PhotoCount);
    private sealed record PhotoSummary(long PhotoId, int Year, string FileName);
}
