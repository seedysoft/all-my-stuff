using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Identity;
using System.Buffers.Text;
using System.ComponentModel.DataAnnotations;

namespace Seedysoft.BlazorWebApp.Server.Components.Account.Pages.Manage;

public partial class RenamePasskey
{
    private Libs.Infrastructure.Identity.Entities.AppUser? user;
    private UserPasskeyInfo? passkey;

    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    [SupplyParameterFromTempData(Name = IdentityRedirectManager.StatusMessageKey)]
    private string? IdentityStatusMessage { get; set; }

    [Parameter]
    public string? Id { get; set; }

    [SupplyParameterFromForm]
    private InputModel Input { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        IdentityStatusMessage = null;
        Input ??= new();

        user = (await UserManager.GetUserAsync(HttpContext.User))!;
        if (user is null)
        {
            RedirectManager.RedirectTo("Account/InvalidUser");
            return;
        }

        byte[] credentialId;
        try
        {
            credentialId = Base64Url.DecodeFromChars(Id);
        }
        catch (FormatException)
        {
            IdentityStatusMessage = "Error: The specified passkey ID had an invalid format.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        passkey = await UserManager.GetPasskeyAsync(user, credentialId);
        if (passkey is null)
        {
            IdentityStatusMessage = "Error: The specified passkey could not be found.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }
    }

    private async Task Rename()
    {
        passkey!.Name = Input.Name;
        IdentityResult result = await UserManager.AddOrUpdatePasskeyAsync(user!, passkey);
        if (!result.Succeeded)
        {
            IdentityStatusMessage = "Error: The passkey could not be updated.";
            RedirectManager.RedirectTo("Account/Manage/Passkeys");
            return;
        }

        IdentityStatusMessage = "Passkey updated successfully.";
        RedirectManager.RedirectTo("Account/Manage/Passkeys");
    }

    private sealed class InputModel
    {
        [Required]
        [StringLength(200, ErrorMessage = "Passkey names must be no longer than {1} characters.")]
        public string Name { get; set; } = string.Empty;
    }
}
