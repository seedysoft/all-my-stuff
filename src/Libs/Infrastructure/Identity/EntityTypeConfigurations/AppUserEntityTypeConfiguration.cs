using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal sealed class AppUserEntityTypeConfiguration : IEntityTypeConfiguration<Entities.AppUser>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.AppUser> builder)
    {
        _ = builder
            .HasMany(static p => p.Roles)
            .WithOne()
            .HasForeignKey(static p => p.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        _ = builder.HasMany(static e => e.Claims)
            .WithOne()
            .HasForeignKey(static e => e.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
