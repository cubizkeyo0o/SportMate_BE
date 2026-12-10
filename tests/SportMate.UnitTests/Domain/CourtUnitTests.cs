using SportMate.Domain.Common;
using SportMate.Domain.Entities;

namespace SportMate.UnitTests.Domain;

public sealed class CourtUnitTests
{
    private static readonly DateTime Now = new(2026, 9, 29, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Now.AddMinutes(5);

    private static CourtUnit Create(decimal price = 100_000m, string name = "  Court 1 ") =>
        new(Guid.NewGuid(), name, Guid.NewGuid(), price, "vnd", Now);

    [Fact]
    public void Constructor_StartsActiveWithTrimmedNameAndUppercaseCurrency()
    {
        var courtUnit = Create();

        Assert.True(courtUnit.IsActive);
        Assert.Equal("Court 1", courtUnit.Name);
        Assert.Equal("VND", courtUnit.Currency);
        Assert.Equal(Now, courtUnit.CreatedAtUtc);
        Assert.Equal(Now, courtUnit.UpdatedAtUtc);
    }

    [Fact]
    public void Constructor_AcceptsZeroPrice()
    {
        Assert.Equal(0m, Create(0m).PricePerHour);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(10.005)]
    [InlineData(100000000)]
    public void Constructor_RejectsInvalidPrices(double price)
    {
        Assert.Throws<DomainException>(() => Create((decimal)price));
    }

    [Theory]
    [InlineData("VN")]
    [InlineData("VNDD")]
    [InlineData("V1D")]
    public void Constructor_RejectsInvalidCurrency(string currency)
    {
        Assert.Throws<DomainException>(() => new CourtUnit(Guid.NewGuid(), "Court 1", Guid.NewGuid(), 1m, currency, Now));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankName(string name)
    {
        Assert.Throws<DomainException>(() => Create(name: name));
    }

    [Fact]
    public void Constructor_RejectsNameLongerThanTheMaximum()
    {
        Assert.Throws<DomainException>(() => Create(name: new string('a', CourtUnit.NameMaxLength + 1)));
    }

    [Fact]
    public void Rename_UpdatesAndTouchesTimestamp_OrIsNoOpWhenUnchanged()
    {
        var courtUnit = Create();

        courtUnit.Rename(" Court 1 ", Later);
        Assert.Equal(Now, courtUnit.UpdatedAtUtc);

        courtUnit.Rename("VIP Court", Later);
        Assert.Equal("VIP Court", courtUnit.Name);
        Assert.Equal(Later, courtUnit.UpdatedAtUtc);
    }

    [Fact]
    public void ChangePrice_UpdatesAndTouchesTimestamp_OrIsNoOpWhenUnchanged()
    {
        var courtUnit = Create();

        courtUnit.ChangePrice(100_000m, "VND", Later);
        Assert.Equal(Now, courtUnit.UpdatedAtUtc);

        courtUnit.ChangePrice(0m, "usd", Later);
        Assert.Equal(0m, courtUnit.PricePerHour);
        Assert.Equal("USD", courtUnit.Currency);
        Assert.Equal(Later, courtUnit.UpdatedAtUtc);
    }

    [Fact]
    public void SetActive_TogglesAndIsNoOpWhenUnchanged()
    {
        var courtUnit = Create();

        courtUnit.SetActive(true, Later);
        Assert.Equal(Now, courtUnit.UpdatedAtUtc);

        courtUnit.SetActive(false, Later);
        Assert.False(courtUnit.IsActive);
        Assert.Equal(Later, courtUnit.UpdatedAtUtc);
    }
}
