using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.EntityTypeConfigurations;

internal abstract class OutboxTableEntityTypeConfigurationT<T> : IEntityTypeConfiguration<T> where T : Entities.OutboxBase
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<T> builder)
    {
        _ = builder
            .Property(static x => x.OutboxId)
            .IsRequired()
            .ValueGeneratedOnAdd();

        _ = builder
            .Property(static x => x.Payload)
            .IsRequired();

        _ = builder
            .Property(static x => x.SubscriptionName)
            .HasConversion<string>()
            .IsRequired();

        _ = builder
            .Property(static x => x.SubscriptionId);

        _ = builder
            .Property(static x => x.SentAtDateTimeOffset)
            .HasConversion(Base.ValueConverters.DatetimeoffsetString.NullableDatetimeoffsetStringValueConverter);
    }
}

internal sealed class OutboxEntityTypeConfiguration
    : OutboxTableEntityTypeConfigurationT<Entities.Outbox>, IEntityTypeConfiguration<Entities.Outbox>
{
    public new void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.Outbox> builder)
    {
        base.Configure(builder);

        _ = builder
            .ToTable(nameof(Entities.Outbox))
            .HasKey(static x => x.OutboxId);
    }
}
