using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class PersonalData
{
    private string? message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        Libs.Infrastructure.Identity.Entities.AppUser? user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
        }
    }
}
