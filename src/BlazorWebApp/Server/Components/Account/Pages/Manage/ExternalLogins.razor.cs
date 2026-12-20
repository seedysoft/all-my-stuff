using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using MudBlazor;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class ExternalLogins
{
    public const string LinkLoginCallbackAction = "LinkLoginCallback";

    private string? message;
    private Libs.Infrastructure.Identity.Entities.AppUser? user;
    private IList<UserLoginInfo>? currentLogins;
    private IList<AuthenticationScheme>? otherLogins;
    private bool showRemoveButton;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
    private string? LoginProvider { get; set; }

    [SupplyParameterFromForm]
    private string? ProviderKey { get; set; }

    [SupplyParameterFromQuery]
    private string? Action { get; set; }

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

        currentLogins = await UserManager.GetLoginsAsync(user);
        otherLogins = [.. (await SignInManager.GetExternalAuthenticationSchemesAsync()).Where(auth => currentLogins.All(ul => auth.Name != ul.LoginProvider))];

        string? passwordHash = null;
        if (UserStore is IUserPasswordStore<Libs.Infrastructure.Identity.Entities.AppUser> userPasswordStore)
        {
            passwordHash = await userPasswordStore.GetPasswordHashAsync(user, HttpContext.RequestAborted);
        }

        showRemoveButton = passwordHash is not null || currentLogins.Count > 1;

        if (HttpMethods.IsGet(HttpContext.Request.Method) && Action == LinkLoginCallbackAction)
        {
            await OnGetLinkLoginCallbackAsync();
        }
    }

    private async Task OnSubmitAsync()
    {
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        IdentityResult result = await UserManager.RemoveLoginAsync(user, LoginProvider!, ProviderKey!);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The external login was not removed.";
            RedirectManager.RedirectToCurrentPage();
        }
        else
        {
            await SignInManager.RefreshSignInAsync(user);
            IdentityStatusMessage = "The external login was removed.";
            RedirectManager.RedirectToCurrentPage();
        }
    }

    private async Task OnGetLinkLoginCallbackAsync()
    {
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        string userId = await UserManager.GetUserIdAsync(user);
        ExternalLoginInfo? info = await SignInManager.GetExternalLoginInfoAsync(userId);
        if (info is null)
        {
            IdentityStatusMessage = "Error: Could not load external login info.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        IdentityResult result = await UserManager.AddLoginAsync(user, info);
        if (result.Succeeded)
        {
            // Clear the existing external cookie to ensure a clean login process
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            IdentityStatusMessage = "The external login was added.";
            RedirectManager.RedirectToCurrentPage();
        }
        else
        {
            IdentityStatusMessage = "Error: The external login was not added. External logins can only be associated with one account.";
            RedirectManager.RedirectToCurrentPage();
        }
    }
}
