using Microsoft.EntityFrameworkCore;

namespace Seedysoft.Photo.Lib.EntityTypeConfigurations;

internal sealed class PhotoEntityTypeConfiguration : IEntityTypeConfiguration<Entities.Photo>
{
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Entities.Photo> builder)
    {
        _ = builder
            .Property(static x => x.PhotoId)
            .IsRequired()
            .ValueGeneratedOnAdd();

        _ = builder
            .Property(static x => x.Year);

        _ = builder
            .Property(static x => x.FileName)
            .IsRequired();

        _ = builder
            .Property(static x => x.Latitude);

        _ = builder
            .Property(static x => x.Longitude);

        _ = builder
            .Property(static x => x.Altitude);

        _ = builder
            .Ignore(static x => x.Location);

        _ = builder
            .ToTable(nameof(Entities.Photo))
            .HasKey(static x => x.PhotoId);

        _ = builder
            .HasMany(static d => d.Tags)
            .WithMany(static p => p.Photos)
            .UsingEntity<Dictionary<string, object>>(
                $"{nameof(Entities.Photo)}{nameof(Entities.Tag)}",
                static r => r.HasOne<Entities.Tag>().WithMany().HasForeignKey(nameof(Entities.Tag.TagId)).OnDelete(DeleteBehavior.Cascade),
                static l => l.HasOne<Entities.Photo>().WithMany().HasForeignKey(nameof(Entities.Photo.PhotoId)).OnDelete(DeleteBehavior.Cascade),
                static j =>
                {
                    _ = j.HasKey(nameof(Entities.Photo.PhotoId), nameof(Entities.Tag.TagId));
                    _ = j.HasIndex([nameof(Entities.Tag.TagId)], "IX_PhotoTag_TagId");
                    _ = j.IndexerProperty<long>(nameof(Entities.Photo.PhotoId));
                    _ = j.IndexerProperty<long>(nameof(Entities.Tag.TagId));
                });

        _ = builder
            .Navigation(static e => e.Tags);
    }
}
