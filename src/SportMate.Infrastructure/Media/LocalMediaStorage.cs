using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SportMate.Application.Media;

namespace SportMate.Infrastructure.Media;

/// <summary>Where uploaded media are stored on disk. <c>Media:RootPath</c> in configuration.</summary>
public sealed class MediaOptions
{
    public const string SectionName = "Media";

    /// <summary>
    /// The folder for uploaded files. Defaults to <c>SportMate/media</c> under the user's local application data
    /// folder, outside the repository.
    /// </summary>
    public string? RootPath { get; set; }
}

/// <summary>
/// Keeps uploaded media as files in one folder. Keys are a new GUID plus the extension, so they never collide
/// and can never point outside the folder; any other key is treated as missing.
/// </summary>
public sealed partial class LocalMediaStorage : IMediaStorage
{
    private readonly string root;

    public LocalMediaStorage(IOptions<MediaOptions> options)
    {
        root = string.IsNullOrWhiteSpace(options.Value.RootPath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SportMate", "media")
            : options.Value.RootPath;
        Directory.CreateDirectory(root);
    }

    public async Task<string> SaveAsync(ReadOnlyMemory<byte> content, string extension, CancellationToken cancellationToken)
    {
        var key = Guid.NewGuid().ToString("N") + extension;
        if (!KeyPattern().IsMatch(key))
        {
            throw new ArgumentException("Unsupported file extension.", nameof(extension));
        }

        await using var file = new FileStream(Path.Combine(root, key), FileMode.CreateNew, FileAccess.Write);
        await file.WriteAsync(content, cancellationToken);
        return key;
    }

    public Stream? OpenRead(string key)
    {
        var path = PathOf(key);
        return path is not null && File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)
            : null;
    }

    public void Delete(string key)
    {
        var path = PathOf(key);
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string? PathOf(string key) => KeyPattern().IsMatch(key) ? Path.Combine(root, key) : null;

    [GeneratedRegex(@"^[0-9a-f]{32}\.(jpg|png|webp)$")]
    private static partial Regex KeyPattern();
}
