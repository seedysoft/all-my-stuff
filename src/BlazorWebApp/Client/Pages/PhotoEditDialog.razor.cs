using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoEditDialog
{
    [Parameter]
    public Models.PhotoRecord Photo { get; set; } = default!;

    [Parameter]
    public List<string> AvailableTags { get; set; } = [];

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback<Models.PhotoUpdateRequest> OnSave { get; set; }

    private HashSet<string> _selectedTags = [];
    private int _year;
    private string _fileName = string.Empty;

    protected override void OnInitialized()
    {
        _selectedTags = [.. Photo.Tags];
        _year = Photo.Year;
        _fileName = Photo.FileName;
    }

    private void ToggleTag(string tag, ChangeEventArgs args) =>
        _ = args.Value is true ? _selectedTags.Add(tag) : _selectedTags.Remove(tag);

    private Task Cancel() => OnCancel.InvokeAsync();

    private Task Save() => OnSave.InvokeAsync(new Models.PhotoUpdateRequest(_year, _fileName.Trim(), [.. _selectedTags]));
}
