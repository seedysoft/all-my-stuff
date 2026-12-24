namespace Seedysoft.Libs.Infrastructure.Identity.Entities;

// Add profile data for application users by adding properties to the AppUser class
public class AppUser : Microsoft.AspNetCore.Identity.IdentityUser<Guid>
{
    public ICollection<Microsoft.AspNetCore.Identity.IdentityUserRole<string>> Roles { get; set; } = [];
    public ICollection<Microsoft.AspNetCore.Identity.IdentityUserClaim<string>> Claims { get; set; } = [];
}
