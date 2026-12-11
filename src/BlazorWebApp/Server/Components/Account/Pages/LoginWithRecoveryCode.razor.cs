using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages;

public partial class LoginWithRecoveryCode
{
    private string? message;
    private Libs.Infrastructure.Identity.Entities.AppUser user = default!;

    [SupplyParameterFromForm]
    private InputModel Input { get; set; } = default!;

    [SupplyParameterFromQuery]
    private string? ReturnUrl { get; set; }

    protected override async Task OnInitializedAsync()
    {
        Input ??= new();
        // Ensure the user has gone through the username & password screen first
        user = await SignInManager.GetTwoFactorAuthenticationUserAsync() ??
            throw new InvalidOperationException("Unable to load two-factor authentication user.");
    }

    private async Task OnValidSubmitAsync()
    {
        string recoveryCode = Input.RecoveryCode.Replace(" ", string.Empty);

        SignInResult result = await SignInManager.TwoFactorRecoveryCodeSignInAsync(recoveryCode);

        string userId = await UserManager.GetUserIdAsync(user);

        if (result.Succeeded)
        {
            if (Logger.IsEnabled(LogLevel.Information))
            {
                Logger.LogInformation("User with ID '{UserId}' logged in with a recovery code.", userId);
            }

            RedirectManager.RedirectTo(ReturnUrl);
        }
        else if (result.IsLockedOut)
        {
            if (Logger.IsEnabled(LogLevel.Warning))
            {
                Logger.LogWarning("User account locked out.");
            }

            RedirectManager.RedirectTo("Account/Lockout");
        }
        else
        {
            Logger.LogWarning("Invalid recovery code entered for user with ID '{UserId}' ", userId);
            message = "Error: Invalid recovery code entered.";
        }
    }

    private sealed class InputModel
    {
        [Required]
        [DataType(DataType.Text)]
        [Display(Name = "Recovery Code")]
        public string RecoveryCode { get; set; } = "";
    }
}
