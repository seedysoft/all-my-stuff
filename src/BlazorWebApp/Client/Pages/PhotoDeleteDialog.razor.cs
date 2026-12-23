using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class PhotoDeleteDialog
{
    [Parameter]
    public Models.PhotoRecord Photo { get; set; } = default!;

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnConfirm { get; set; }

    private Task Cancel() => OnCancel.InvokeAsync();
    private Task Confirm() => OnConfirm.InvokeAsync();
}
