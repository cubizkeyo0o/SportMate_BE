using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportMate.Domain.Entities;

namespace SportMate.Infrastructure.Persistence.Configurations;

internal sealed class CourtMediaConfiguration : IEntityTypeConfiguration<CourtMedia>
{
    public void Configure(EntityTypeBuilder<CourtMedia> builder)
    {
        builder.ToTable("court_media", t =>
        {
            t.HasCheckConstraint("ck_court_media_kind", "kind IN (1, 2)");
            // Exactly one source: an uploaded file or an external URL. Videos are always links.
            t.HasCheckConstraint(
                "ck_court_media_source",
                "(storage_key IS NULL AND external_url IS NOT NULL) OR (storage_key IS NOT NULL AND external_url IS NULL)");
            t.HasCheckConstraint("ck_court_media_video_link", "kind = 1 OR external_url IS NOT NULL");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Kind).HasConversion<byte>().IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(CourtMedia.StorageKeyMaxLength);
        builder.Property(x => x.ExternalUrl).HasMaxLength(CourtMedia.UrlMaxLength);
        builder.Property(x => x.Caption).HasMaxLength(CourtMedia.CaptionMaxLength);
        builder.Property(x => x.Credit).HasMaxLength(CourtMedia.CreditMaxLength);
        builder.Property(x => x.SortOrder).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();

        // Venues and court units are never deleted, so both relationships restrict deletes.
        builder.HasOne(x => x.Court)
            .WithMany()
            .HasForeignKey(x => x.CourtId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.CourtUnit)
            .WithMany()
            .HasForeignKey(x => x.CourtUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CourtId, x.CourtUnitId, x.SortOrder });
        builder.HasIndex(x => x.StorageKey).IsUnique();
    }
}
