using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages;

public partial class InvalidUser
{
    private string? message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    protected override void OnInitialized() => message = $"Error: Unable to load user with ID '{UserManager.GetUserId(HttpContext.User)}'.";
}
