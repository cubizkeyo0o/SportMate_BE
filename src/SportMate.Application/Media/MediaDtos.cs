using SportMate.Domain.Entities;
using SportMate.Domain.Enums;

namespace SportMate.Application.Media;

/// <summary>
/// A photo or video. <paramref name="Url"/> is absolute for external media (a video link or a seed image) and
/// a path on this API (<c>/api/v1/media/{key}</c>, open to everyone) for an uploaded photo; clients resolve it
/// against the API base URL. <paramref name="CourtUnitId"/> is null for media of the venue as a whole.
/// <paramref name="ThumbnailUrl"/> is a preview image for a video (YouTube's), otherwise null.
/// </summary>
public sealed record MediaResponse(
    Guid Id,
    Guid? CourtUnitId,
    MediaKind Kind,
    string Url,
    string? ThumbnailUrl,
    string? Caption,
    string? Credit,
    int SortOrder)
{
    public const string FilePath = "/api/v1/media/";

    public static MediaResponse From(CourtMedia media) => new(
        media.Id,
        media.CourtUnitId,
        media.Kind,
        media.StorageKey is not null ? FilePath + media.StorageKey : media.ExternalUrl!,
        media.Kind == MediaKind.Video ? MediaInputRules.YouTubeThumbnail(media.ExternalUrl!) : null,
        media.Caption,
        media.Credit,
        media.SortOrder);
}

/// <summary>
/// Adds a video link. <paramref name="Url"/> must be a YouTube video link (youtube.com/watch?v=, youtu.be/,
/// youtube.com/shorts/). <paramref name="CourtUnitId"/> is null for a video of the venue as a whole.
/// </summary>
public sealed record AddVideoRequest(string? Url, Guid? CourtUnitId, string? Caption);
