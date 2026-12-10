using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportMate.Domain.Entities;

namespace SportMate.Infrastructure.Persistence.Configurations;

internal sealed class CourtUnitConfiguration : IEntityTypeConfiguration<CourtUnit>
{
    public void Configure(EntityTypeBuilder<CourtUnit> builder)
    {
        builder.ToTable("court_units", t =>
            t.HasCheckConstraint("ck_court_units_price_per_hour", "price_per_hour >= 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.Name).HasMaxLength(CourtUnit.NameMaxLength).IsRequired();
        builder.Property(x => x.PricePerHour).HasPrecision(10, 2).IsRequired();
        builder.Property(x => x.Currency).HasColumnType("char(3)").IsRequired();
        builder.Property(x => x.IsActive).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();

        // Court units are deactivated, never deleted, so both relationships restrict deletes.
        builder.HasOne(x => x.Court)
            .WithMany(c => c.CourtUnits)
            .HasForeignKey(x => x.CourtId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Sport)
            .WithMany()
            .HasForeignKey(x => x.SportId)
            .OnDelete(DeleteBehavior.Restrict);

        // Names are unique per venue; MySQL's default utf8mb4 collation makes this case-insensitive.
        builder.HasIndex(x => new { x.CourtId, x.Name }).IsUnique();

        // Target of the composite FK from bookings, guaranteeing bookings.court_id is the unit's venue.
        builder.HasAlternateKey(x => new { x.Id, x.CourtId });
    }
}
