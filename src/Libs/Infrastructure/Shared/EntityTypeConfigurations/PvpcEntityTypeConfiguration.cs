using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.EntityTypeConfigurations;

internal sealed class PvpcEntityTypeConfiguration : IEntityTypeConfiguration<Entities.Pvpc>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.Pvpc> builder)
    {
        _ = builder
            .Property(static x => x.AtDateTimeOffset)
            .HasConversion(Base.ValueConverters.DatetimeoffsetString.DatetimeoffsetStringValueConverter);

        _ = builder
            .Property(static x => x.MWhPriceInEuros);

        _ = builder
            .ToTable(nameof(Entities.Pvpc))
            .HasKey(static x => x.AtDateTimeOffset);
    }
}
