using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoViewDialog
{
    [Parameter]
    public Models.PhotoRecord Photo { get; set; } = default!;

    [Parameter]
    public string PhotoUrl { get; set; } = string.Empty;

    [Parameter]
    public EventCallback OnClose { get; set; }

    private Task Close() => OnClose.InvokeAsync();
}
