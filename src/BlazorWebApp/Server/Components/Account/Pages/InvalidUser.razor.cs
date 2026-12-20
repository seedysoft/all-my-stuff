using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages;

public partial class InvalidUser
{
    [Inject] private Microsoft.AspNetCore.Identity.UserManager<Libs.Infrastructure.Identity.Entities.AppUser> UserManager { get; set; } = default!;

    private string? message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    protected override void OnInitialized() => message = $"Error: Unable to load user with ID '{UserManager.GetUserId(HttpContext.User)}'.";
}
