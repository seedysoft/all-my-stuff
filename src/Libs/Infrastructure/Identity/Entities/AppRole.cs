namespace Seedysoft.Libs.Infrastructure.Identity.Entities;

// Add profile data for application roles by adding properties to the AppRole class
public class AppRole : Microsoft.AspNetCore.Identity.IdentityRole<Guid>
{
    public static AppRole AdminRole
    {
        get
        {
            return new AppRole()
            {
                Id = Guid.Parse("97FCC702-9058-4E77-81E3-5763F3B8E4E9"),
                Name = "Admin",
                NormalizedName = "Admin".ToUpperInvariant()
            };
        }
    }
}
