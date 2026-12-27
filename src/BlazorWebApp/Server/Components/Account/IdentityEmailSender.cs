namespace Seedysoft.BlazorWebApp.Server.Components.Account;

internal sealed class IdentityEmailSender : Microsoft.AspNetCore.Identity.IEmailSender<Libs.Infrastructure.Identity.Entities.AppUser>
{
    [Microsoft.AspNetCore.Components.Inject]
    private Libs.SmtpService.Services.SmtpService EmailSender { get; set; } = default!;

    public Task SendConfirmationLinkAsync(Libs.Infrastructure.Identity.Entities.AppUser user, string email, string confirmationLink) =>
        EmailSender.SendEmailAsync(email, "Confirm your email", $"Please confirm your account by <a href='{confirmationLink}'>clicking here</a>. If you didn't request this email confirmation, you can ignore this email.");

    public Task SendPasswordResetLinkAsync(Libs.Infrastructure.Identity.Entities.AppUser user, string email, string resetLink) =>
        EmailSender.SendEmailAsync(email, "Reset your password", $"Please reset your password by <a href='{resetLink}'>clicking here</a>. If you didn't request a password reset, you can ignore this email.");

    public Task SendPasswordResetCodeAsync(Libs.Infrastructure.Identity.Entities.AppUser user, string email, string resetCode) =>
        EmailSender.SendEmailAsync(email, "Reset your password", $"Please reset your password using the following code: {resetCode}. If you didn't request a password reset, you can ignore this email.");
}
