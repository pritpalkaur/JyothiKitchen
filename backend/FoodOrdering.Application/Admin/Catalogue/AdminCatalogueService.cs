using FoodOrdering.Application.Common.Images;
using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Text;
using FoodOrdering.Domain.Catalog;
using Microsoft.Extensions.Logging;

namespace FoodOrdering.Application.Admin.Catalogue;

public interface IAdminCatalogueService
{
    Task<IReadOnlyList<AdminMenuItemDto>> GetMenuItemsAsync(AdminMenuQuery query, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> GetMenuItemAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> CreateMenuItemAsync(SaveMenuItemRequest request, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> UpdateMenuItemAsync(int id, SaveMenuItemRequest request, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> SetAvailabilityAsync(int id, bool isAvailable, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> UploadImageAsync(int id, Stream content, long length, CancellationToken cancellationToken = default);
    Task<Result<AdminMenuItemDto>> RemoveImageAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminOptionGroupDto>> GetOptionGroupsAsync(CancellationToken cancellationToken = default);
}

internal sealed class AdminCatalogueService(
    IAdminCatalogueRepository repository,
    IImageStorage images,
    IUnitOfWork unitOfWork,
    ILogger<AdminCatalogueService> logger) : IAdminCatalogueService
{
    private const string ImageFolder = "menu";

    public async Task<IReadOnlyList<AdminMenuItemDto>> GetMenuItemsAsync(AdminMenuQuery query, CancellationToken cancellationToken = default)
    {
        var normalised = query with { Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim() };
        var items = await repository.GetMenuItemsAsync(normalised, cancellationToken);
        return items.Select(ToDto).ToList();
    }

    public async Task<Result<AdminMenuItemDto>> GetMenuItemAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await repository.GetMenuItemAsync(id, cancellationToken);
        return item is null ? AdminCatalogueErrors.MenuItemNotFound(id) : ToDto(item);
    }

    public async Task<Result<AdminMenuItemDto>> CreateMenuItemAsync(SaveMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = new MenuItem { Slug = await UniqueSlugAsync(request.Name, cancellationToken) };
        var applied = await ApplyAsync(item, request, cancellationToken);
        if (applied.IsFailure) return applied.Error;

        repository.Add(item);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin created dish {MenuItemId} {Slug}", item.Id, item.Slug);
        return ToDto(item);
    }

    public async Task<Result<AdminMenuItemDto>> UpdateMenuItemAsync(int id, SaveMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await repository.GetMenuItemAsync(id, cancellationToken);
        if (item is null) return AdminCatalogueErrors.MenuItemNotFound(id);

        var applied = await ApplyAsync(item, request, cancellationToken);
        if (applied.IsFailure) return applied.Error;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin updated dish {MenuItemId}", item.Id);
        return ToDto(item);
    }

    public async Task<Result<AdminMenuItemDto>> SetAvailabilityAsync(int id, bool isAvailable, CancellationToken cancellationToken = default)
    {
        var item = await repository.GetMenuItemAsync(id, cancellationToken);
        if (item is null) return AdminCatalogueErrors.MenuItemNotFound(id);

        item.IsAvailable = isAvailable;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Admin set dish {MenuItemId} available={IsAvailable}", id, isAvailable);
        return ToDto(item);
    }

    public async Task<Result<AdminMenuItemDto>> UploadImageAsync(int id, Stream content, long length, CancellationToken cancellationToken = default)
    {
        if (length <= 0) return AdminCatalogueErrors.ImageEmpty;
        if (length > ImageFormat.MaxBytes) return AdminCatalogueErrors.ImageTooLarge;

        var item = await repository.GetMenuItemAsync(id, cancellationToken);
        if (item is null) return AdminCatalogueErrors.MenuItemNotFound(id);

        // Buffer (≤ 2 MB) so the real size and the magic bytes can be checked before anything is written.
        using var buffer = new MemoryStream();
        await CopyWithLimitAsync(content, buffer, ImageFormat.MaxBytes, cancellationToken);
        if (buffer.Length == 0) return AdminCatalogueErrors.ImageEmpty;
        if (buffer.Length > ImageFormat.MaxBytes) return AdminCatalogueErrors.ImageTooLarge;

        var extension = ImageFormat.DetectExtension(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (extension is null) return AdminCatalogueErrors.ImageUnsupported;

        buffer.Position = 0;
        var newUrl = await images.SaveAsync(buffer, ImageFolder, extension, cancellationToken);
        var oldUrl = item.ImageUrl;
        item.ImageUrl = newUrl;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await images.DeleteAsync(newUrl, CancellationToken.None); // don't leave an orphan file
            throw;
        }

        if (oldUrl is not null) await images.DeleteAsync(oldUrl, cancellationToken);
        logger.LogInformation("Admin uploaded picture for dish {MenuItemId}: {ImageUrl}", id, newUrl);
        return ToDto(item);
    }

    public async Task<Result<AdminMenuItemDto>> RemoveImageAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await repository.GetMenuItemAsync(id, cancellationToken);
        if (item is null) return AdminCatalogueErrors.MenuItemNotFound(id);

        var oldUrl = item.ImageUrl;
        item.ImageUrl = null;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (oldUrl is not null) await images.DeleteAsync(oldUrl, cancellationToken);
        return ToDto(item);
    }

    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetCategoriesAsync(cancellationToken))
            .Select(c => new AdminCategoryDto(c.Id, c.Name, c.Slug, c.IsActive, c.MenuItems.Count))
            .ToList();

    public async Task<IReadOnlyList<AdminOptionGroupDto>> GetOptionGroupsAsync(CancellationToken cancellationToken = default) =>
        (await repository.GetOptionGroupsAsync(cancellationToken))
            .Select(g => new AdminOptionGroupDto(g.Id, g.Name, g.Description,
                g.Choices.OrderBy(c => c.DisplayOrder).Select(c => c.Name).ToList()))
            .ToList();

    private async Task<Result> ApplyAsync(MenuItem item, SaveMenuItemRequest request, CancellationToken cancellationToken)
    {
        var category = await repository.GetCategoryAsync(request.CategoryId, cancellationToken);
        if (category is null) return AdminCatalogueErrors.CategoryNotFound;

        var groupIds = request.OptionGroupIds ?? [];
        if (groupIds.Count > 0)
        {
            var existing = await repository.GetExistingOptionGroupIdsAsync(groupIds, cancellationToken);
            if (existing.Count != groupIds.Distinct().Count()) return AdminCatalogueErrors.OptionGroupNotFound;
        }

        item.Name = request.Name.Trim();
        item.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        item.Category = category;
        item.CategoryId = category.Id;
        item.Price = request.Price;
        item.IsVegetarian = request.IsVegetarian;
        item.IsVegan = request.IsVegan;
        item.SpiceLevel = request.SpiceLevel;
        item.IsAvailable = request.IsAvailable;
        item.IsFeatured = request.IsFeatured;
        item.DisplayOrder = request.DisplayOrder;

        // Replace option-group links, keeping the order the admin chose.
        var wanted = groupIds.Select((groupId, index) => (groupId, index)).ToList();
        foreach (var link in item.OptionGroups.Where(l => !groupIds.Contains(l.OptionGroupId)).ToList())
            item.OptionGroups.Remove(link);
        foreach (var (groupId, index) in wanted)
        {
            var link = item.OptionGroups.FirstOrDefault(l => l.OptionGroupId == groupId);
            if (link is null) item.OptionGroups.Add(new MenuItemOptionGroup { OptionGroupId = groupId, DisplayOrder = index });
            else link.DisplayOrder = index;
        }

        return Result.Success();
    }

    private async Task<string> UniqueSlugAsync(string name, CancellationToken cancellationToken)
    {
        var baseSlug = Slug.From(name);
        var slug = baseSlug;
        for (var n = 2; await repository.SlugExistsAsync(slug, cancellationToken); n++)
            slug = $"{baseSlug}-{n}";
        return slug;
    }

    private static async Task CopyWithLimitAsync(Stream source, Stream destination, long limit, CancellationToken cancellationToken)
    {
        var chunk = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            total += read;
            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            if (total > limit) return; // caller rejects; stop reading
        }
    }

    private static AdminMenuItemDto ToDto(MenuItem i) => new(
        i.Id, i.Name, i.Slug, i.Description, i.ImageUrl, i.Price, i.IsVegetarian, i.IsVegan, i.SpiceLevel,
        i.IsAvailable, i.IsFeatured, i.DisplayOrder, i.CategoryId, i.Category.Name,
        i.OptionGroups.OrderBy(l => l.DisplayOrder).Select(l => l.OptionGroupId).ToList(),
        i.CreatedAtUtc, i.UpdatedAtUtc);
}
