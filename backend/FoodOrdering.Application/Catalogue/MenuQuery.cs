using FluentValidation;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Application.Catalogue;

/// <summary>Query-string filters for <c>GET /api/v1/menu</c>.</summary>
public sealed class MenuQuery
{
    /// <summary>Category slug, e.g. "biryani-rice".</summary>
    public string? Category { get; init; }

    /// <summary>Only vegetarian dishes.</summary>
    public bool? Vegetarian { get; init; }

    /// <summary>Only vegan dishes.</summary>
    public bool? Vegan { get; init; }

    /// <summary>Hide dishes hotter than this (None, Mild, Medium, Hot).</summary>
    public SpiceLevel? MaxSpice { get; init; }

    /// <summary>Only featured dishes.</summary>
    public bool? Featured { get; init; }

    /// <summary>Text to find in the dish name or description.</summary>
    public string? Search { get; init; }
}

public sealed class MenuQueryValidator : AbstractValidator<MenuQuery>
{
    public MenuQueryValidator()
    {
        RuleFor(x => x.Category).MaximumLength(120);
        RuleFor(x => x.Search).MaximumLength(50);
        RuleFor(x => x.MaxSpice).IsInEnum();
    }
}
