using Microsoft.EntityFrameworkCore;
using SportMate.Application.Common;
using SportMate.Application.Courts;
using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Media;

/// <summary>
/// Photos and videos of a venue and its court units (docs/BUSINESS_RULES.md section 8.1), managed by Admin and
/// the venue's CourtOwner like other court information. Everyone sees them through court discovery.
/// </summary>
public sealed class CourtMediaService(IApplicationDbContext db, IMediaStorage storage, TimeProvider timeProvider)
{
    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Every photo and video of the venue: the venue's own first, then by court unit, each in order.</summary>
    public async Task<IReadOnlyList<MediaResponse>> ListAsync(
        Guid courtId, Guid actorId, UserRole actorRole, CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        var media = await db.CourtMedia
            .AsNoTracking()
            .Where(m => m.CourtId == courtId)
            .ToListAsync(cancellationToken);
        return Ordered(media).Select(MediaResponse.From).ToList();
    }

    /// <summary>
    /// Stores an uploaded photo (JPEG, PNG or WebP, at most <see cref="MediaInputRules.MaxImageBytes"/>) after
    /// the venue's or court unit's other media.
    /// </summary>
    public async Task<MediaResponse> AddImageAsync(
        Guid courtId,
        Guid actorId,
        UserRole actorRole,
        ReadOnlyMemory<byte> content,
        Guid? courtUnitId,
        string? caption,
        CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        var errors = new ValidationErrors();
        string? extension = null;
        if (content.IsEmpty)
        {
            errors.Add("file", "A photo is required.");
        }
        else if (content.Length > MediaInputRules.MaxImageBytes)
        {
            errors.Add("file", $"A photo can be at most {MediaInputRules.MaxImageBytes / (1024 * 1024)} MB.");
        }
        else
        {
            extension = MediaInputRules.ImageExtension(content.Span);
            if (extension is null)
            {
                errors.Add("file", "Only JPEG, PNG and WebP photos can be uploaded.");
            }
        }

        CheckCaption(caption, errors);
        errors.ThrowIfAny();
        var sortOrder = await NextSortOrderAsync(courtId, courtUnitId, cancellationToken);

        var key = await storage.SaveAsync(content, extension!, cancellationToken);
        try
        {
            var media = CourtMedia.UploadedImage(courtId, courtUnitId, key, caption, sortOrder, UtcNow);
            db.CourtMedia.Add(media);
            await db.SaveChangesAsync(cancellationToken);
            return MediaResponse.From(media);
        }
        catch
        {
            // No row refers to the file, so it must not stay behind.
            storage.Delete(key);
            throw;
        }
    }

    /// <summary>Adds a YouTube video link after the venue's or court unit's other media.</summary>
    public async Task<MediaResponse> AddVideoAsync(
        Guid courtId, Guid actorId, UserRole actorRole, AddVideoRequest request, CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        var errors = new ValidationErrors();
        var videoId = MediaInputRules.YouTubeVideoId(request.Url);
        if (videoId is null)
        {
            errors.Add("url", "Enter a YouTube video link, for example https://www.youtube.com/watch?v=....");
        }

        CheckCaption(request.Caption, errors);
        errors.ThrowIfAny();
        var sortOrder = await NextSortOrderAsync(courtId, request.CourtUnitId, cancellationToken);

        var media = CourtMedia.VideoLink(
            courtId, request.CourtUnitId, MediaInputRules.YouTubeUrl(videoId!), request.Caption, sortOrder, UtcNow);
        db.CourtMedia.Add(media);
        await db.SaveChangesAsync(cancellationToken);
        return MediaResponse.From(media);
    }

    /// <summary>Moves the item before the others of its venue or court unit; for a venue photo, that makes it the cover.</summary>
    public async Task<MediaResponse> MoveFirstAsync(
        Guid courtId, Guid mediaId, Guid actorId, UserRole actorRole, CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        var media = await FindAsync(courtId, mediaId, cancellationToken);
        var first = await db.CourtMedia
            .Where(m => m.CourtId == courtId && m.CourtUnitId == media.CourtUnitId)
            .MinAsync(m => m.SortOrder, cancellationToken);
        if (first < media.SortOrder)
        {
            media.MoveTo(first - 1);
            await db.SaveChangesAsync(cancellationToken);
        }

        return MediaResponse.From(media);
    }

    /// <summary>Deletes the item and its file. Media are not history, so nothing is kept.</summary>
    public async Task DeleteAsync(
        Guid courtId, Guid mediaId, Guid actorId, UserRole actorRole, CancellationToken cancellationToken)
    {
        await CourtAccess.EnsureCanManageAsync(db, courtId, actorId, actorRole, cancellationToken);
        var media = await FindAsync(courtId, mediaId, cancellationToken);
        db.CourtMedia.Remove(media);
        await db.SaveChangesAsync(cancellationToken);
        if (media.StorageKey is not null)
        {
            storage.Delete(media.StorageKey);
        }
    }

    /// <summary>Venue media first, then each court unit's, each by sort order.</summary>
    internal static IEnumerable<CourtMedia> Ordered(IEnumerable<CourtMedia> media) =>
        media.OrderBy(m => m.CourtUnitId.HasValue)
            .ThenBy(m => m.CourtUnitId)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAtUtc)
            .ThenBy(m => m.Id);

    private static void CheckCaption(string? caption, ValidationErrors errors)
    {
        if (caption is not null && caption.Trim().Length > CourtMedia.CaptionMaxLength)
        {
            errors.Add("caption", $"Caption must be at most {CourtMedia.CaptionMaxLength} characters.");
        }
    }

    /// <summary>
    /// The sort order after the last item of the venue (or of its court unit). 404 for a court unit of
    /// another venue; 409 when the venue or court unit already has as many items as allowed.
    /// </summary>
    private async Task<int> NextSortOrderAsync(Guid courtId, Guid? courtUnitId, CancellationToken cancellationToken)
    {
        if (courtUnitId is not null
            && !await db.CourtUnits.AnyAsync(u => u.Id == courtUnitId && u.CourtId == courtId, cancellationToken))
        {
            throw new NotFoundException("Court unit not found.");
        }

        var orders = await db.CourtMedia
            .Where(m => m.CourtId == courtId && m.CourtUnitId == courtUnitId)
            .Select(m => m.SortOrder)
            .ToListAsync(cancellationToken);
        var limit = courtUnitId is null ? MediaInputRules.MaxVenueItems : MediaInputRules.MaxCourtUnitItems;
        if (orders.Count >= limit)
        {
            throw new ConflictException(courtUnitId is null
                ? $"A venue can have at most {limit} photos and videos."
                : $"A court can have at most {limit} photos and videos.");
        }

        return orders.Count == 0 ? 0 : orders.Max() + 1;
    }

    private async Task<CourtMedia> FindAsync(Guid courtId, Guid mediaId, CancellationToken cancellationToken) =>
        await db.CourtMedia.FirstOrDefaultAsync(m => m.Id == mediaId && m.CourtId == courtId, cancellationToken)
        ?? throw new NotFoundException("Photo or video not found.");
}
