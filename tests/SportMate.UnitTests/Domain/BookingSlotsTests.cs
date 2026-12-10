using System.Globalization;
using SportMate.Domain.Common;
using SportMate.Domain.Entities;

namespace SportMate.UnitTests.Domain;

public sealed class BookingSlotsTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid CourtSportId = Guid.NewGuid();

    private static TimeOnly T(string value) => TimeOnly.Parse(value, CultureInfo.InvariantCulture);

    private static decimal D(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static CourtSportPricePeriod Period(string startsAt, string endsAt, string price) =>
        new(CourtSportId, DayOfWeek.Monday, T(startsAt), T(endsAt), D(price), Now);

    [Theory]
    [InlineData("06:00", true)]
    [InlineData("06:30", true)]
    [InlineData("23:30", true)]
    [InlineData("06:15", false)]
    [InlineData("06:29", false)]
    public void IsBoundary_AcceptsOnlyHourAndHalfHour(string time, bool expected) =>
        Assert.Equal(expected, BookingSlots.IsBoundary(T(time)));

    [Fact]
    public void Between_ListsThirtyMinuteSlots()
    {
        var slots = BookingSlots.Between(T("06:00"), T("07:30")).ToList();

        Assert.Equal([(T("06:00"), T("06:30")), (T("06:30"), T("07:00")), (T("07:00"), T("07:30"))], slots);
    }

    [Theory]
    [InlineData("100000", "06:00", "07:00", "100000.00")]
    [InlineData("150000", "06:00", "07:30", "225000.00")]
    [InlineData("0.01", "06:00", "06:30", "0.01")] // 0.005 rounds away from zero
    [InlineData("0", "06:00", "08:00", "0.00")]
    public void TotalPrice_WithoutPeriods_UsesDefaultHourlyPrice(string price, string from, string to, string expected) =>
        Assert.Equal(D(expected), BookingSlots.TotalPrice(D(price), [], T(from), T(to)));

    [Fact]
    public void TotalPrice_SumsEachSlotAtThePriceOfItsPeriod()
    {
        // Default 100k; 17:00-19:00 at 160k; 19:00-22:00 at 200k.
        var periods = new[] { Period("17:00", "19:00", "160000"), Period("19:00", "22:00", "200000") };

        // 16:00-17:00 default (100k) + 17:00-19:00 (2 x 160k) + 19:00-19:30 (half of 200k).
        var total = BookingSlots.TotalPrice(D("100000"), periods, T("16:00"), T("19:30"));

        Assert.Equal(D("520000.00"), total);
    }

    [Fact]
    public void PricePerHourAt_FallsBackToDefaultOutsidePeriods()
    {
        var periods = new[] { Period("17:00", "19:00", "160000") };

        Assert.Equal(D("160000"), BookingSlots.PricePerHourAt(D("100000"), periods, T("18:30"), T("19:00")));
        Assert.Equal(D("100000"), BookingSlots.PricePerHourAt(D("100000"), periods, T("19:00"), T("19:30")));
    }

    [Theory]
    [InlineData("06:15", "07:00")]
    [InlineData("06:00", "07:10")]
    public void PricePeriod_RejectsTimesOffTheHalfHour(string startsAt, string endsAt) =>
        Assert.Throws<DomainException>(() => Period(startsAt, endsAt, "100000"));

    [Fact]
    public void PricePeriod_RejectsEmptyRangeAndNegativePrice()
    {
        Assert.Throws<DomainException>(() => Period("08:00", "08:00", "100000"));
        Assert.Throws<DomainException>(() => Period("08:00", "09:00", "-1"));
    }

    [Fact]
    public void PricePeriod_TouchingPeriodsDoNotOverlap()
    {
        var period = Period("17:00", "19:00", "160000");

        Assert.False(period.Overlaps(DayOfWeek.Monday, T("19:00"), T("20:00")));
        Assert.True(period.Overlaps(DayOfWeek.Monday, T("18:30"), T("20:00")));
        Assert.False(period.Overlaps(DayOfWeek.Tuesday, T("18:00"), T("20:00")));
    }

    [Fact]
    public void PricePeriod_ChangeUpdatesValuesAndTimestamp()
    {
        var period = Period("17:00", "19:00", "160000");
        var later = Now.AddMinutes(5);

        period.Change(DayOfWeek.Friday, T("18:00"), T("20:00"), D("180000"), later);

        Assert.Equal(DayOfWeek.Friday, period.DayOfWeek);
        Assert.Equal(T("18:00"), period.StartsAt);
        Assert.Equal(D("180000"), period.PricePerHour);
        Assert.Equal(later, period.UpdatedAtUtc);
    }
}
