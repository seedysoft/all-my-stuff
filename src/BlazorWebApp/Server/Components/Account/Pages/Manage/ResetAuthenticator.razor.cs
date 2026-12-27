using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class ResetAuthenticator
{
    private string? message;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    protected override void OnInitialized()
    {
        message = IdentityStatusMessage;
        IdentityStatusMessage = null;
    }

    private async Task OnSubmitAsync()
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        _ = await UserManager.SetTwoFactorEnabledAsync(user, false);
        _ = await UserManager.ResetAuthenticatorKeyAsync(user);
        string userId = await UserManager.GetUserIdAsync(user);
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("User with ID '{UserId}' has reset their authentication app key.", userId);

        await SignInManager.RefreshSignInAsync(user);

        IdentityStatusMessage = "Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.";
        RedirectManager.RedirectTo("Account/Manage/EnableAuthenticator");
    }
}
