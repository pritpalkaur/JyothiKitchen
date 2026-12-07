using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Application.Catalogue;

/// <param name="ItemCount">Number of dishes currently available in this category.</param>
public sealed record CategoryDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    int ItemCount);

/// <summary>A dish as shown in menu listings. <c>Price</c> is SGD, GST inclusive.</summary>
public sealed record MenuItemSummaryDto(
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
    string CategoryName,
    string CategorySlug,
    bool HasOptions);

/// <summary>A dish with all its customisation options.</summary>
public sealed record MenuItemDetailDto(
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
    string CategoryName,
    string CategorySlug,
    IReadOnlyList<OptionGroupDto> OptionGroups);

public sealed record OptionGroupDto(
    int Id,
    string Name,
    string? Description,
    SelectionType SelectionType,
    int MinSelections,
    int MaxSelections,
    bool IsRequired,
    IReadOnlyList<OptionChoiceDto> Choices);

public sealed record OptionChoiceDto(int Id, string Name, decimal PriceAdjustment, bool IsDefault, bool IsAvailable);

/// <param name="Includes">What the deal includes, e.g. "Choose 2 curries".</param>
public sealed record DealSummaryDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    decimal Price,
    DateTime? ValidToUtc,
    IReadOnlyList<string> Includes);

public sealed record DealDetailDto(
    int Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    decimal Price,
    DateTime? ValidToUtc,
    IReadOnlyList<DealSlotDto> Slots);

public sealed record DealSlotDto(int Id, string Name, int Quantity, IReadOnlyList<DealSlotItemDto> EligibleItems);

public sealed record DealSlotItemDto(
    int Id,
    string Name,
    string Slug,
    string? ImageUrl,
    bool IsVegetarian,
    bool IsVegan,
    SpiceLevel SpiceLevel,
    bool IsAvailable,
    bool HasOptions);
