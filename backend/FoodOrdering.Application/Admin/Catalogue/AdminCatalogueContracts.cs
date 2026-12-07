using FluentValidation;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Application.Admin.Catalogue;

/// <summary>A dish as the admin sees it: includes unavailable dishes and inactive categories.</summary>
public sealed record AdminMenuItemDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    decimal Price,
    bool IsVegetarian,
    bool IsVegan,
    SpiceLevel SpiceLevel,
    bool IsAvailable,
    bool IsFeatured,
    int DisplayOrder,
    int CategoryId,
    string CategoryName,
    IReadOnlyList<int> OptionGroupIds,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record AdminCategoryDto(int Id, string Name, string Slug, bool IsActive, int ItemCount);

public sealed record AdminOptionGroupDto(int Id, string Name, string? Description, IReadOnlyList<string> Choices);

/// <summary>Create or update a dish. The slug is generated from the name on create and then kept stable.</summary>
public sealed record SaveMenuItemRequest(
    string Name,
    string? Description,
    int CategoryId,
    decimal Price,
    bool IsVegetarian,
    bool IsVegan,
    SpiceLevel SpiceLevel,
    bool IsAvailable,
    bool IsFeatured,
    int DisplayOrder,
    IReadOnlyList<int>? OptionGroupIds);

public sealed class SaveMenuItemRequestValidator : AbstractValidator<SaveMenuItemRequest>
{
    public SaveMenuItemRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150)
            .Must(n => n is null || n.Trim().Length >= 2).WithMessage("Name must be at least 2 characters.");
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.CategoryId).GreaterThan(0).WithMessage("Choose a category.");
        RuleFor(x => x.Price).InclusiveBetween(0m, 1000m)
            .Must(p => decimal.Round(p, 2) == p).WithMessage("Price can have at most 2 decimal places.");
        RuleFor(x => x.SpiceLevel).IsInEnum();
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, 10_000);
        RuleFor(x => x.IsVegetarian).Equal(true).When(x => x.IsVegan)
            .WithMessage("A vegan dish must also be marked vegetarian.");
        RuleFor(x => x.OptionGroupIds)
            .Must(ids => ids is null || ids.Count <= 10).WithMessage("A dish can have at most 10 option groups.")
            .Must(ids => ids is null || ids.Distinct().Count() == ids.Count).WithMessage("Option groups must not repeat.");
    }
}

public sealed record SetAvailabilityRequest(bool IsAvailable);

public sealed record AdminMenuQuery(string? Search = null, int? CategoryId = null);

/// <summary>Write access to the catalogue for admins. Returned entities are tracked.</summary>
public interface IAdminCatalogueRepository
{
    Task<IReadOnlyList<MenuItem>> GetMenuItemsAsync(AdminMenuQuery query, CancellationToken cancellationToken = default);
    Task<MenuItem?> GetMenuItemAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<Category?> GetCategoryAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OptionGroup>> GetOptionGroupsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetExistingOptionGroupIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default);
    void Add(MenuItem item);
}

public static class AdminCatalogueErrors
{
    public static Error MenuItemNotFound(int id) => Error.NotFound("menu_item_not_found", $"No dish found with id {id}.");
    public static readonly Error CategoryNotFound = Error.Validation("category_not_found", "The selected category does not exist.");
    public static readonly Error OptionGroupNotFound = Error.Validation("option_group_not_found", "One or more option groups do not exist.");
    public static readonly Error ImageEmpty = Error.Validation("image_empty", "Choose a picture to upload.");
    public static readonly Error ImageTooLarge = Error.Validation("image_too_large", "Pictures must be 2 MB or smaller.");
    public static readonly Error ImageUnsupported = Error.Validation("image_unsupported", "Pictures must be JPEG, PNG or WebP.");
}
