using SportMate.Domain.Common;
using SportMate.Domain.Enums;

namespace SportMate.Domain.Entities;

/// <summary>
/// A photo or video of a venue (<see cref="Court"/>), or of one of its court units when
/// <see cref="CourtUnitId"/> is set, so players can judge the court before booking. A photo is either a file
/// uploaded to SportMate (<see cref="StorageKey"/>) or an external image URL (development seed data); a video is
/// always an external link (YouTube). Media are presentation, not history: deleting one removes it for good.
/// Lower <see cref="SortOrder"/> comes first; the first photo of the venue is its cover.
/// </summary>
public sealed class CourtMedia : Entity
{
    public const int StorageKeyMaxLength = 64;
    public const int UrlMaxLength = 500;
    public const int CaptionMaxLength = 200;
    public const int CreditMaxLength = 200;

    private CourtMedia()
    {
    }

    private CourtMedia(
        Guid courtId,
        Guid? courtUnitId,
        MediaKind kind,
        string? storageKey,
        string? externalUrl,
        string? caption,
        string? credit,
        int sortOrder,
        DateTime utcNow)
    {
        CourtId = courtId;
        CourtUnitId = courtUnitId;
        Kind = kind;
        StorageKey = storageKey;
        ExternalUrl = externalUrl;
        Caption = Guard.Optional(caption, CaptionMaxLength, nameof(caption));
        Credit = Guard.Optional(credit, CreditMaxLength, nameof(credit));
        SortOrder = sortOrder;
        CreatedAtUtc = Guard.Utc(utcNow, nameof(utcNow));
    }

    /// <summary>A photo uploaded to SportMate and stored under <paramref name="storageKey"/>.</summary>
    public static CourtMedia UploadedImage(
        Guid courtId, Guid? courtUnitId, string storageKey, string? caption, int sortOrder, DateTime utcNow) =>
        new(courtId, courtUnitId, MediaKind.Image,
            Guard.NotBlank(storageKey, StorageKeyMaxLength, nameof(storageKey)), null, caption, null, sortOrder, utcNow);

    /// <summary>A video link, already checked and normalized by the application.</summary>
    public static CourtMedia VideoLink(
        Guid courtId, Guid? courtUnitId, string url, string? caption, int sortOrder, DateTime utcNow) =>
        new(courtId, courtUnitId, MediaKind.Video, null,
            Guard.NotBlank(url, UrlMaxLength, nameof(url)), caption, null, sortOrder, utcNow);

    public Guid CourtId { get; private set; }

    public Court Court { get; private set; } = null!;

    /// <summary>The court unit shown, or null for a photo or video of the venue as a whole.</summary>
    public Guid? CourtUnitId { get; private set; }

    public CourtUnit? CourtUnit { get; private set; }

    public MediaKind Kind { get; private set; }

    /// <summary>Set for an uploaded file, otherwise null.</summary>
    public string? StorageKey { get; private set; }

    /// <summary>Set for a video link or an external image, otherwise null.</summary>
    public string? ExternalUrl { get; private set; }

    public string? Caption { get; private set; }

    /// <summary>Who took the photo and where it comes from, for images under a free licence.</summary>
    public string? Credit { get; private set; }

    public int SortOrder { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public void MoveTo(int sortOrder) => SortOrder = sortOrder;
}
