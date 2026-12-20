using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using System.Buffers.Text;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class Passkeys
{
    private const int MaxPasskeyCount = 10;

    private string? message;
    private Libs.Infrastructure.Identity.Entities.AppUser? user;
    private IList<UserPasskeyInfo>? currentPasskeys;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [SupplyParameterFromForm]
    private string? Action { get; set; }

    [SupplyParameterFromForm]
    private string? CredentialId { get; set; }

    [SupplyParameterFromForm(FormName = "add-passkey")]
    private PasskeyInputModel Input { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        message = IdentityStatusMessage;
        IdentityStatusMessage = null;
        Input ??= new();

        user = await UserManager.GetUserAsync(HttpContext.User);
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        currentPasskeys = await UserManager.GetPasskeysAsync(user);
    }

    private async Task AddPasskey()
    {
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        if (!string.IsNullOrEmpty(Input.Error))
        {
            IdentityStatusMessage = $"Error: {Input.Error}";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        if (string.IsNullOrEmpty(Input.CredentialJson))
        {
            IdentityStatusMessage = "Error: The browser did not provide a passkey.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        if (currentPasskeys!.Count >= MaxPasskeyCount)
        {
            IdentityStatusMessage = "Error: You have reached the maximum number of allowed passkeys.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        PasskeyAttestationResult attestationResult = await SignInManager.PerformPasskeyAttestationAsync(Input.CredentialJson);
        if (!attestationResult.Succeeded)
        {
            IdentityStatusMessage = $"Error: Could not add the passkey: {attestationResult.Failure.Message}";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // If the authenticator is known, assign the inferred name
        if (PasskeyAuthenticators.TryGetDefaultDisplayName(attestationResult.Passkey, out string? defaultName))
        {
            attestationResult.Passkey.Name = defaultName;
        }

        IdentityResult addPasskeyResult = await UserManager.AddOrUpdatePasskeyAsync(user, attestationResult.Passkey);
        if (!addPasskeyResult.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be added to your account.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // If a name was inferred, go back to the passkeys list
        if (!string.IsNullOrEmpty(attestationResult.Passkey.Name))
        {
            IdentityStatusMessage = "Your passkey was added successfully.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        // For unknown authenticators, prompt the user to enter a name
        string credentialIdBase64Url = Base64Url.EncodeToString(attestationResult.Passkey.CredentialId);
        RedirectManager.RedirectTo($"Account/Manage/RenamePasskey/{credentialIdBase64Url}");
    }

    private async Task UpdatePasskey()
    {
        switch (Action)
        {
            case "rename":
                RedirectManager.RedirectTo($"Account/Manage/RenamePasskey/{CredentialId}");
                break;
            case "delete":
                await DeletePasskey();
                break;
            default:
                IdentityStatusMessage = $"Error: Unknown action '{Action}'.";
                RedirectManager.RedirectToCurrentPage();
                break;
        }
    }

    private async Task DeletePasskey()
    {
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(CredentialId);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        IdentityResult result = await UserManager.RemovePasskeyAsync(user, credentialId);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be deleted.";
            RedirectManager.RedirectToCurrentPage();
            return;
        }

        IdentityStatusMessage = "Passkey deleted successfully.";
        RedirectManager.RedirectToCurrentPage();
    }
}
