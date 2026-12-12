using System.Text.RegularExpressions;

namespace SportMate.Application.Media;

/// <summary>Checks for uploaded photos and video links (docs/BUSINESS_RULES.md section 8.1).</summary>
public static partial class MediaInputRules
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const int MaxVenueItems = 20;
    public const int MaxCourtUnitItems = 10;

    /// <summary>
    /// The file extension for a JPEG, PNG or WebP image recognised from its first bytes (never from its name or
    /// declared content type), or null for anything else.
    /// </summary>
    public static string? ImageExtension(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            return ".jpg";
        }

        if (content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ".png";
        }

        if (content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }

    /// <summary>The content type served for a stored key, by its extension.</summary>
    public static string ContentType(string key) => Path.GetExtension(key) switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        _ => "application/octet-stream"
    };

    /// <summary>
    /// The YouTube video id of a youtube.com/watch?v=, youtu.be/, youtube.com/shorts/ or youtube.com/embed/
    /// link (http or https, with or without www. or m.), or null.
    /// </summary>
    public static string? YouTubeVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var match = YouTubeLink().Match(url.Trim());
        return match.Success ? match.Groups["id"].Value : null;
    }

    /// <summary>The canonical link stored for a YouTube video id.</summary>
    public static string YouTubeUrl(string videoId) => $"https://www.youtube.com/watch?v={videoId}";

    public static string? YouTubeThumbnail(string url)
    {
        var id = YouTubeVideoId(url);
        return id is null ? null : $"https://img.youtube.com/vi/{id}/hqdefault.jpg";
    }

    [GeneratedRegex(
        @"^https?://(?:(?:www\.|m\.)?youtube\.com/(?:watch\?(?:.*&)?v=|shorts/|embed/)|youtu\.be/)(?<id>[A-Za-z0-9_-]{11})(?:[?&#/].*)?$",
        RegexOptions.IgnoreCase)]
    private static partial Regex YouTubeLink();
}
