using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.EntityTypeConfigurations;

internal sealed class SubscriberEntityTypeConfiguration : IEntityTypeConfiguration<Entities.Subscriber>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.Subscriber> builder)
    {
        _ = builder
            .Property(static e => e.SubscriberId)
            .IsRequired()
            .ValueGeneratedOnAdd();

        _ = builder
            .Property(static s => s.Firstname)
            .HasConversion(Base.ValueConverters.StringEncrypted.StringEncryptedValueConverter);

        _ = builder
            .Property(static e => e.TelegramUserId)
            .HasColumnType("TEXT")
            .HasConversion(Base.ValueConverters.LongEncrypted.NullableStringEncryptedValueConverter);

        _ = builder
            .Property(static s => s.MailAddress)
            .HasConversion(Base.ValueConverters.StringEncrypted.NullableStringEncryptedValueConverter);

        _ = builder
            .ToTable(nameof(Entities.Subscriber))
            .HasKey(static e => e.SubscriberId);

        _ = builder
            .HasMany(static s => s.Subscriptions)
            .WithMany(static s => s.Subscribers)
            .UsingEntity<Entities.SubscriberSubscription>(
                static s => s.HasOne<Entities.Subscription>().WithMany().HasForeignKey(static e => e.SubscriptionId).OnDelete(DeleteBehavior.Cascade),
                static s => s.HasOne<Entities.Subscriber>().WithMany().HasForeignKey(static e => e.SubscriberId).OnDelete(DeleteBehavior.Cascade),
                static s => s.ToTable($"{nameof(Entities.Subscriber)}{nameof(Entities.Subscription)}").HasKey(static e => new { e.SubscriberId, e.SubscriptionId }));

        _ = builder
            .Navigation(static e => e.Subscriptions);
    }
}
