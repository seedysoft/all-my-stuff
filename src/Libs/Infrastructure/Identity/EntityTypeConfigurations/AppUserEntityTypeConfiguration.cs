using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal sealed class AppUserEntityTypeConfiguration : IEntityTypeConfiguration<Entities.AppUser>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.AppUser> builder)
    {
        //_ = builder
        //    .Property(static x => x.AtDateTimeOffset)
        //    .HasConversion(Base.ValueConverters.DatetimeoffsetString.DatetimeoffsetStringValueConverter);

        //_ = builder
        //    .Property(static x => x.MWhPriceInEuros);

        //_ = builder
        //    .ToTable(nameof(Entities.Pvpc))
        //    .HasKey(static x => x.AtDateTimeOffset);
    }
}
