using SportMate.Domain.Common;

namespace SportMate.Domain.Entities;

/// <summary>
/// One bookable physical court inside a venue (<see cref="Court"/>), for example "Court 1", named by its
/// manager. It is set up for exactly one sport, which cannot change afterwards because bookings refer to it,
/// and has its own default hourly price. Bookings conflict per court unit. Never hard-deleted: removing a
/// court unit deactivates it so bookings keep referring to it.
/// </summary>
public sealed class CourtUnit : Entity
{
    public const int NameMaxLength = 100;

    private CourtUnit()
    {
    }

    public CourtUnit(Guid courtId, string name, Guid sportId, decimal pricePerHour, string currency, DateTime utcNow)
    {
        CourtId = courtId;
        Name = Guard.NotBlank(name, NameMaxLength, nameof(name));
        SportId = sportId;
        PricePerHour = Guard.Money(pricePerHour, nameof(pricePerHour), allowZero: true);
        Currency = Guard.Currency(currency);
        IsActive = true;
        CreatedAtUtc = Guard.Utc(utcNow, nameof(utcNow));
        UpdatedAtUtc = utcNow;
    }

    /// <summary>
    /// The venue this court unit belongs to.
    /// </summary>
    public Guid CourtId { get; private set; }

    public Court Court { get; private set; } = null!;

    /// <summary>
    /// Unique within the venue (case-insensitive).
    /// </summary>
    public string Name { get; private set; } = null!;

    public Guid SportId { get; private set; }

    public Sport Sport { get; private set; } = null!;

    public decimal PricePerHour { get; private set; }

    public string Currency { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Weekly time ranges with their own hourly price; <see cref="PricePerHour"/> applies to every other time.
    /// </summary>
    public ICollection<CourtUnitPricePeriod> PricePeriods { get; private set; } = new List<CourtUnitPricePeriod>();

    /// <summary>
    /// Callers must check the name is not used by another court unit of the venue. Setting the current name is a no-op.
    /// </summary>
    public void Rename(string name, DateTime utcNow)
    {
        name = Guard.NotBlank(name, NameMaxLength, nameof(name));
        Guard.Utc(utcNow, nameof(utcNow));
        if (name == Name)
        {
            return;
        }

        Name = name;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>
    /// The price is per hour and may be zero. Setting the current price is a no-op.
    /// </summary>
    public void ChangePrice(decimal pricePerHour, string currency, DateTime utcNow)
    {
        pricePerHour = Guard.Money(pricePerHour, nameof(pricePerHour), allowZero: true);
        currency = Guard.Currency(currency);
        Guard.Utc(utcNow, nameof(utcNow));
        if (pricePerHour == PricePerHour && currency == Currency)
        {
            return;
        }

        PricePerHour = pricePerHour;
        Currency = currency;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>
    /// Setting the current state is a no-op. Callers must not reactivate a court unit whose sport is inactive.
    /// </summary>
    public void SetActive(bool isActive, DateTime utcNow)
    {
        Guard.Utc(utcNow, nameof(utcNow));
        if (isActive == IsActive)
        {
            return;
        }

        IsActive = isActive;
        UpdatedAtUtc = utcNow;
    }
}
