using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal sealed class AppUserEntityTypeConfiguration : IEntityTypeConfiguration<Entities.AppUser>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.AppUser> builder)
    {
        _ = builder
            .HasMany(p => p.Roles)
            .WithOne()
            .HasForeignKey(p => p.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        _ = builder.HasMany(e => e.Claims)
            .WithOne()
            .HasForeignKey(e => e.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
