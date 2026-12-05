using MudBlazor;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoLibrary
{
    private const int PageSize = 60;
    private bool _isLoading = true;
    private string? _loadError;
    private string _searchText = string.Empty;
    private string _selectedTag = string.Empty;
    private string _locationFilter = "all";
    private int _selectedYear;
    private int _currentPage = 1;
    private long? _expandedTagPhotoId;
    private string? _operationError;

    private List<PhotoRecord> Photos { get; set; } = [];
    private List<string> Tags { get; set; } = [];
    private List<int> Years => [.. Photos.Select(static photo => photo.Year).Distinct().OrderDescending()];

    private List<PhotoRecord> FilteredPhotos => [.. Photos.Where(photo =>
        (_selectedYear == 0 || photo.Year == _selectedYear)
        && (_selectedTag.Length == 0 || photo.Tags.Contains(_selectedTag, StringComparer.OrdinalIgnoreCase))
        && (_searchText.Length == 0
            || photo.FileName.Contains(_searchText, StringComparison.OrdinalIgnoreCase)
            || photo.Tags.Any(tag => tag.Contains(_searchText, StringComparison.OrdinalIgnoreCase)))
        && (_locationFilter == "all"
            || (_locationFilter == "located" && photo.HasLocation)
            || (_locationFilter == "unlocated" && !photo.HasLocation))
    )];

    private int PageCount => Math.Max(1, (int)Math.Ceiling(FilteredPhotos.Count / (double)PageSize));
    private List<PhotoRecord> VisiblePhotos => [.. FilteredPhotos.Skip((_currentPage - 1) * PageSize).Take(PageSize)];

    protected override Task OnInitializedAsync() => LoadPhotosAsync();

    private async Task LoadPhotosAsync()
    {
        _isLoading = true;
        _loadError = null;

        try
        {
            Task<List<PhotoRecord>?> photosTask = Http.GetFromJsonAsync<List<PhotoRecord>>(new Uri(new Uri(Navigation.BaseUri), "get-photos"));
            Task<List<PhotoTagSummary>?> tagsTask = Http.GetFromJsonAsync<List<PhotoTagSummary>>(new Uri(new Uri(Navigation.BaseUri), "get-photo-tags"));
            await Task.WhenAll(photosTask, tagsTask);
            Photos = await photosTask
                ?? throw new System.Text.Json.JsonException("The photos response was empty.");
            Tags = [.. (await tagsTask
                ?? throw new System.Text.Json.JsonException("The photo tags response was empty.")).Select(static tag => tag.Text)];
            ResetPage();
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException)
        {
            Logger.LogError(exception, "Unable to load photos.");
            _loadError = "Photos could not be loaded. Please try again.";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void ResetPage() => _currentPage = 1;
    private void PreviousPage() => _currentPage--;
    private void NextPage() => _currentPage++;

    private void ToggleTags(long photoId) => _expandedTagPhotoId = _expandedTagPhotoId == photoId ? null : photoId;

    private async Task ViewPhotoAsync(PhotoRecord photo)
    {
        DialogParameters parameters = new()
        {
            [nameof(PhotoViewDialog.Photo)] = photo,
            [nameof(PhotoViewDialog.PhotoUrl)] = GetPhotoUrl(photo.PhotoId),
        };
        DialogOptions options = new() { CloseButton = true, FullWidth = true, MaxWidth = MaxWidth.Large };
        _ = await DialogService.ShowAsync<PhotoViewDialog>(photo.FileName, parameters, options);
    }

    private async Task EditPhotoAsync(PhotoRecord photo)
    {
        _operationError = null;
        DialogParameters parameters = new()
        {
            [nameof(PhotoEditDialog.Photo)] = photo,
            [nameof(PhotoEditDialog.AvailableTags)] = Tags,
        };
        IDialogReference dialog = await DialogService.ShowAsync<PhotoEditDialog>("Edit photo", parameters);
        DialogResult? result = await dialog.Result;
        if (result?.Canceled != false || result.Data is not PhotoUpdateRequest request)
            return;

        try
        {
            using HttpResponseMessage response = await Http.PutAsJsonAsync(
                new Uri(new Uri(Navigation.BaseUri), $"get-photos/{photo.PhotoId}"), request);
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                _operationError = "The year and filename must point to an existing photo file, and tags must be valid.";
                return;
            }

            _ = response.EnsureSuccessStatusCode();
            int photoIndex = Photos.FindIndex(item => item.PhotoId == photo.PhotoId);
            if (photoIndex >= 0)
            {
                Photos[photoIndex] = photo with { Year = request.Year, FileName = request.FileName, Tags = request.Tags };
                Photos = [.. Photos.OrderByDescending(static item => item.Year).ThenBy(static item => item.FileName)];
                ResetPage();
            }
        }
        catch (HttpRequestException exception)
        {
            Logger.LogError(exception, "Unable to update photo {PhotoId}.", photo.PhotoId);
            _operationError = "Photo details could not be updated. Please try again.";
        }
    }

    private async Task DeletePhotoAsync(PhotoRecord photo)
    {
        _operationError = null;
        DialogParameters parameters = new()
        {
            [nameof(PhotoDeleteDialog.Photo)] = photo,
        };
        IDialogReference dialog = await DialogService.ShowAsync<PhotoDeleteDialog>("Remove photo", parameters);
        DialogResult? result = await dialog.Result;
        if (result?.Canceled != false || result.Data is not true)
            return;

        try
        {
            using HttpResponseMessage response = await Http.DeleteAsync(
                new Uri(new Uri(Navigation.BaseUri), $"get-photos/{photo.PhotoId}"));
            _ = response.EnsureSuccessStatusCode();
            _ = Photos.RemoveAll(item => item.PhotoId == photo.PhotoId);
            _expandedTagPhotoId = null;
            if (_currentPage > PageCount)
                _currentPage = PageCount;
        }
        catch (HttpRequestException exception)
        {
            Logger.LogError(exception, "Unable to remove photo {PhotoId}.", photo.PhotoId);
            _operationError = "The photo could not be removed from the database. Please try again.";
        }
    }

    private string GetPhotoUrl(long photoId) => new Uri(new Uri(Navigation.BaseUri), $"get-photo/{photoId}").ToString();
}

public sealed record PhotoRecord(long PhotoId, int Year, string FileName, List<string> Tags, bool HasLocation);
public sealed record PhotoUpdateRequest(int Year, string FileName, List<string> Tags);

internal sealed record PhotoTagSummary(long TagId, string Text, int PhotoCount);
