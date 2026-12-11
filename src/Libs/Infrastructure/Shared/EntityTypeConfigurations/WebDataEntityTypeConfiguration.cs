using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.EntityTypeConfigurations;

internal abstract class WebDataEntityTypeConfigurationT<T> : IEntityTypeConfiguration<T> where T : Entities.WebDataBase
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> builder)
    {
        _ = builder
            .Property(static x => x.SubscriptionId);

        _ = builder
            .Property(static x => x.WebUrl)
            .IsRequired();

        _ = builder
            .Property(static x => x.Description)
            .IsRequired();

        _ = builder
            .Property(static x => x.CurrentWebContent);

        _ = builder
            .Property(static x => x.SeenAtDateTimeOffset)
            .HasConversion(Base.ValueConverters.DatetimeoffsetString.NullableDatetimeoffsetStringValueConverter);

        _ = builder
            .Property(static x => x.UpdatedAtDateTimeOffset)
            .HasConversion(Base.ValueConverters.DatetimeoffsetString.NullableDatetimeoffsetStringValueConverter);

        _ = builder
            .Property(static x => x.IgnoreChangeWhen);

        _ = builder
            .Property(static x => x.CssSelector)
            .HasDefaultValue("body");

        _ = builder
            .Property(static x => x.TakeAboveBelowLines)
            .HasDefaultValue(3);
    }
}

internal sealed class WebDataEntityTypeConfiguration
    : WebDataEntityTypeConfigurationT<Entities.WebData>, IEntityTypeConfiguration<Entities.WebData>
{
    public new void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.WebData> builder)
    {
        base.Configure(builder);

        _ = builder
            .Ignore(static x => x.DataToSend);

        _ = builder
            .ToTable(nameof(Entities.WebData))
            .HasKey(static x => x.SubscriptionId);
    }
}
