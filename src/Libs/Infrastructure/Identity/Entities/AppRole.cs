namespace Seedysoft.Libs.Infrastructure.Identity.Entities;

// Add profile data for application roles by adding properties to the AppRole class
public class AppRole : Microsoft.AspNetCore.Identity.IdentityRole<Guid>
{
    public static class Names
    {
        public const string Admin = nameof(Admin);
        public const string User = nameof(User);
    }

    public static AppRole AdminRole
    {
        get
        {
            return new AppRole()
            {
                Id = Guid.Parse("97FCC702-9058-4E77-81E3-5763F3B8E4E9"),
                Name = Names.Admin,
                NormalizedName = Names.Admin.ToUpperInvariant(),
            };
        }
    }
    public static AppRole UserRole
    {
        get
        {
            return new AppRole()
            {
                Id = Guid.Parse("C9BF5916-0FD8-4043-A42F-073707C5B8E1"),
                Name = Names.User,
                NormalizedName = Names.User.ToUpperInvariant(),
            };
        }
    }

    public ICollection<Microsoft.AspNetCore.Identity.IdentityRoleClaim<Guid>> Claims { get; set; } = [];
}
