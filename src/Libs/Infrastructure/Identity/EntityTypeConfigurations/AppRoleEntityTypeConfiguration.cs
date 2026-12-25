using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal sealed class AppRoleEntityTypeConfiguration : IEntityTypeConfiguration<Entities.AppRole>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.AppRole> builder)
    {
        _ = builder
            .HasMany(static r => r.Claims).WithOne()
            .HasForeignKey(static r => r.RoleId).IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
