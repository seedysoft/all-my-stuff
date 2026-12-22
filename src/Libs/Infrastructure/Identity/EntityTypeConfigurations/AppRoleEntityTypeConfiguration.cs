using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Identity.EntityTypeConfigurations;

internal sealed class AppRoleEntityTypeConfiguration : IEntityTypeConfiguration<Entities.AppRole>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.AppRole> builder)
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
