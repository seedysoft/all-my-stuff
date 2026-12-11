using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class PersonalData
{
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectToInvalidUser(UserManager, HttpContext);
        }
    }
}
