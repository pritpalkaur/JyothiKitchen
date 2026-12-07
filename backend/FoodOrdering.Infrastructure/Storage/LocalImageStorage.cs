using FoodOrdering.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodOrdering.Infrastructure.Storage;

/// <summary>Bound from "ImageStorage".</summary>
public sealed class ImageStorageOptions
{
    public const string SectionName = "ImageStorage";

    /// <summary>Folder on disk where uploads are written. Relative paths are resolved against the app's content root.</summary>
    public string RootPath { get; set; } = "wwwroot/uploads";

    /// <summary>URL prefix the folder is served from.</summary>
    public string RequestPath { get; set; } = "/uploads";
}

/// <summary>
/// Saves pictures to the local disk under random names (the uploader's file name is never used).
/// Swap for blob storage in production by registering another <see cref="IImageStorage"/>.
/// </summary>
internal sealed class LocalImageStorage(IOptions<ImageStorageOptions> options, ILogger<LocalImageStorage> logger) : IImageStorage
{
    private static readonly HashSet<string> AllowedExtensions = [".jpg", ".png", ".webp"];
    private readonly ImageStorageOptions _options = options.Value;

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        if (!AllowedExtensions.Contains(extension)) throw new ArgumentException("Unsupported extension.", nameof(extension));
        if (!IsSafeSegment(folder)) throw new ArgumentException("Invalid folder.", nameof(folder));

        var directory = Path.Combine(Path.GetFullPath(_options.RootPath), folder);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(directory, fileName);
        await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        return $"{_options.RequestPath.TrimEnd('/')}/{folder}/{fileName}";
    }

    public Task DeleteAsync(string url, CancellationToken cancellationToken = default)
    {
        var prefix = _options.RequestPath.TrimEnd('/') + "/";
        if (!url.StartsWith(prefix, StringComparison.Ordinal)) return Task.CompletedTask; // not ours (e.g. external URL)

        var relative = url[prefix.Length..].Split('/');
        if (relative.Length != 2 || !relative.All(IsSafeSegment)) return Task.CompletedTask;

        var root = Path.GetFullPath(_options.RootPath);
        var path = Path.GetFullPath(Path.Combine(root, relative[0], relative[1]));
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return Task.CompletedTask;

        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Could not delete image {Url}", url);
        }

        return Task.CompletedTask;
    }

    private static bool IsSafeSegment(string segment) =>
        segment.Length is > 0 and <= 100
        && segment.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
        && !segment.Contains("..", StringComparison.Ordinal);
}
