namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoLibrary
{
    private const int PageSize = 60;
    private bool _isLoading = true;
    private string? _loadError;
    private string _searchText = string.Empty;
    private string[] _selectedTags = [];
    private int[] _selectedYears = [];
    private string _locationFilter = "all";
    private int _currentPage = 1;
    private string? _operationError;
    private Models.PhotoRecord? _viewingPhoto;
    private Models.PhotoRecord? _editingPhoto;
    private Models.PhotoRecord? _deletingPhoto;

    private List<Models.PhotoRecord> Photos { get; set; } = [];
    private List<string> Tags { get; set; } = [];
    private List<int> Years => [.. Photos.Select(static photo => photo.Year).Distinct().OrderDescending()];

    private List<Models.PhotoRecord> FilteredPhotos => [.. Photos.Where(photo =>
        (_selectedYears.Length == 0 || _selectedYears.Contains( photo.Year ))
        && (_selectedTags.Length == 0 || _selectedTags.Any(x=> photo.Tags.Contains(x)))
        && (_searchText.Length == 0
            || photo.FileName.Contains(_searchText, StringComparison.OrdinalIgnoreCase)
            || photo.Tags.Any(tag => tag.Contains(_searchText, StringComparison.OrdinalIgnoreCase)))
        && (_locationFilter == "all"
            || (_locationFilter == "located" && photo.HasLocation)
            || (_locationFilter == "unlocated" && !photo.HasLocation))
    )];

    private int PageCount => Math.Max(1, (int)Math.Ceiling(FilteredPhotos.Count / (double)PageSize));
    private List<Models.PhotoRecord> VisiblePhotos => [.. FilteredPhotos.Skip((_currentPage - 1) * PageSize).Take(PageSize)];

    protected override async Task OnInitializedAsync() => await LoadPhotosAsync();

    private async Task LoadPhotosAsync()
    {
        _isLoading = true;
        _loadError = null;

        try
        {
            Task<List<Models.PhotoRecord>?> photosTask = Http.GetFromJsonAsync<List<Models.PhotoRecord>>(new Uri(new Uri(Navigation.BaseUri), "get-photos"));
            Task<List<Models.PhotoTagSummary>?> tagsTask = Http.GetFromJsonAsync<List<Models.PhotoTagSummary>>(new Uri(new Uri(Navigation.BaseUri), "get-photo-tags"));
            await Task.WhenAll(photosTask, tagsTask);
            Photos = await photosTask
                ?? throw new System.Text.Json.JsonException("The photos response was empty.");
            Tags = [.. (await tagsTask
                ?? throw new System.Text.Json.JsonException("The photo tags response was empty.")).Select(static tag => tag.Text)];

            _selectedYears = [.. Photos.Select(static x => x.Year).Distinct()];
            _selectedTags = [.. Tags];

            //                                      TODO: allow filtering years and tags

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

    private void ViewPhoto(Models.PhotoRecord photo) => _viewingPhoto = photo;
    private void EditPhoto(Models.PhotoRecord photo)
    {
        _operationError = null;
        _editingPhoto = photo;
    }
    private void DeletePhoto(Models.PhotoRecord photo)
    {
        _operationError = null;
        _deletingPhoto = photo;
    }
    private void ClosePhotoView() => _viewingPhoto = null;
    private void ClosePhotoEditor() => _editingPhoto = null;
    private void CloseDeleteConfirmation() => _deletingPhoto = null;

    private async Task SavePhotoAsync(Models.PhotoUpdateRequest request)
    {
        Models.PhotoRecord? photo = _editingPhoto;
        _editingPhoto = null;
        if (photo is null)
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

    private async Task ConfirmDeleteAsync()
    {
        Models.PhotoRecord? photo = _deletingPhoto;
        _deletingPhoto = null;
        if (photo is null)
            return;

        try
        {
            using HttpResponseMessage response = await Http.DeleteAsync(
                new Uri(new Uri(Navigation.BaseUri), $"get-photos/{photo.PhotoId}"));
            _ = response.EnsureSuccessStatusCode();
            _ = Photos.RemoveAll(item => item.PhotoId == photo.PhotoId);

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
