using Microsoft.AspNetCore.Components;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class ResetAuthenticator
{
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    private async Task OnSubmitAsync()
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectToInvalidUser(UserManager, HttpContext);
            return;
        }

        _ = await UserManager.SetTwoFactorEnabledAsync(user, false);
        _ = await UserManager.ResetAuthenticatorKeyAsync(user);
        string userId = await UserManager.GetUserIdAsync(user);
        if (Logger.IsEnabled(LogLevel.Information))
            Logger.LogInformation("User with ID '{UserId}' has reset their authentication app key.", userId);

        await SignInManager.RefreshSignInAsync(user);

        RedirectManager.RedirectToWithStatus(
            "Account/Manage/EnableAuthenticator",
            "Your authenticator app key has been reset, you will need to configure your authenticator app using the new key.",
            HttpContext);
    }
}
