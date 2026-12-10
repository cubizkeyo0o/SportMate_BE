using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportMate.Domain.Entities;

namespace SportMate.Infrastructure.Persistence.Configurations;

internal sealed class CourtSportPricePeriodConfiguration : IEntityTypeConfiguration<CourtSportPricePeriod>
{
    public void Configure(EntityTypeBuilder<CourtSportPricePeriod> builder)
    {
        builder.ToTable("court_sport_price_periods", t =>
        {
            t.HasCheckConstraint("ck_court_sport_price_periods_day_of_week", "day_of_week BETWEEN 0 AND 6");
            t.HasCheckConstraint("ck_court_sport_price_periods_time_range", "starts_at < ends_at");
            t.HasCheckConstraint("ck_court_sport_price_periods_price", "price_per_hour >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        // System.DayOfWeek: Sunday = 0 ... Saturday = 6.
        builder.Property(x => x.DayOfWeek).HasConversion<byte>().IsRequired();
        builder.Property(x => x.StartsAt).IsRequired();
        builder.Property(x => x.EndsAt).IsRequired();
        builder.Property(x => x.PricePerHour).HasPrecision(10, 2).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();

        // Price periods are configuration of the court-sport, not history (bookings keep their own price).
        builder.HasOne(x => x.CourtSport)
            .WithMany(cs => cs.PricePeriods)
            .HasForeignKey(x => x.CourtSportId)
            .OnDelete(DeleteBehavior.Cascade);

        // The application rejects overlapping periods; the unique index is only a backstop.
        builder.HasIndex(x => new { x.CourtSportId, x.DayOfWeek, x.StartsAt }).IsUnique();
    }
}
