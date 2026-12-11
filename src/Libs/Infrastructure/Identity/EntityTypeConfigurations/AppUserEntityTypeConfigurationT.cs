using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal abstract class AppUserEntityTypeConfigurationT<T> : IEntityTypeConfiguration<T> where T : Entities.AppUser
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        _ = builder
            .Property(static x => x.Id)
            .HasColumnType("BLOB")
            .HasConversion(Base.ValueConverters.GuidBytes.GuidBytesValueConverter)
            .IsFixedLength();
    }
}
