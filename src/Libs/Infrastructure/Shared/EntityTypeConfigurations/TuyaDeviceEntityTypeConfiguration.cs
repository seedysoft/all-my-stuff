using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Libs.Infrastructure.Shared.EntityTypeConfigurations;

internal sealed class TuyaDeviceEntityTypeConfiguration : IEntityTypeConfiguration<Entities.TuyaDevice>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.TuyaDevice> builder)
    {
        _ = builder
            .Property(static s => s.Id)
            .ValueGeneratedNever();

        _ = builder
            .Property(static s => s.Address)
            .HasConversion<string>();

        _ = builder
            .Property(static s => s.Version)
            .IsRequired();

        _ = builder
            .Property(static s => s.LocalKey)
            .IsRequired();

        _ = builder
            .ToTable(nameof(Entities.TuyaDevice))
            .HasKey(static s => s.Id);
    }
}
