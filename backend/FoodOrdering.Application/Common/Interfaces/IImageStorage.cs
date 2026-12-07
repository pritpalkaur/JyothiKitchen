namespace FoodOrdering.Application.Common.Interfaces;

/// <summary>Stores uploaded pictures and returns the URL they are served from.</summary>
public interface IImageStorage
{
    /// <param name="folder">Logical folder, e.g. "menu".</param>
    /// <param name="extension">File extension including the dot, e.g. ".jpg".</param>
    /// <returns>Public URL path, e.g. "/uploads/menu/3f2a….jpg".</returns>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    /// <summary>Deletes a file previously returned by <see cref="SaveAsync"/>. Unknown URLs are ignored.</summary>
    Task DeleteAsync(string url, CancellationToken cancellationToken = default);
}
