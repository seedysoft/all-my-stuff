using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class Disable2fa
{
    private string? message;
    private Libs.Infrastructure.Identity.Entities.AppUser? user;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        message = IdentityStatusMessage;
        IdentityStatusMessage = null;

        user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (HttpMethods.IsGet(HttpContext.Request.Method) && !await UserManager.GetTwoFactorEnabledAsync(user))
        {
            throw new InvalidOperationException("Cannot disable 2FA for user as it's not currently enabled.");
        }
    }

    private async Task OnSubmitAsync()
    {
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        IdentityResult disable2faResult = await UserManager.SetTwoFactorEnabledAsync(user, false);
        if (!disable2faResult.Succeeded)
        {
            throw new InvalidOperationException("Unexpected error occurred disabling 2FA.");
        }

        string userId = await UserManager.GetUserIdAsync(user);
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("User with ID '{UserId}' has disabled 2fa.", userId);
        IdentityStatusMessage = "2fa has been disabled. You can reenable 2fa when you setup an authenticator app";
        RedirectManager.RedirectTo("Account/Manage/TwoFactorAuthentication");
    }
}
