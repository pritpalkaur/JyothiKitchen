using FoodOrdering.Api.Common;
using FoodOrdering.Application.Catalogue;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers;

[Route(ApiRoutes.V1 + "/menu")]
public sealed class MenuController(ICatalogueService catalogue) : ApiControllerBase
{
    /// <summary>Browse dishes, optionally filtered. Sold-out dishes are included with <c>isAvailable: false</c>.</summary>
    /// <remarks>Example: <c>GET /api/v1/menu?category=vegetarian-curries&amp;maxSpice=Mild</c></remarks>
    /// <response code="200">Dishes in menu order.</response>
    /// <response code="400">Invalid filter values.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MenuItemSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<MenuItemSummaryDto>>> GetMenu(
        [FromQuery] MenuQuery query, CancellationToken cancellationToken) =>
        Ok(await catalogue.GetMenuAsync(query, cancellationToken));

    /// <summary>A dish with its customisation options (spice level, portion size, add-ons).</summary>
    /// <param name="slug">Dish slug, e.g. "butter-chicken".</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <response code="200">The dish.</response>
    /// <response code="404">No such dish.</response>
    [HttpGet("{slug:maxlength(170)}")]
    [ProducesResponseType(typeof(MenuItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemDetailDto>> GetBySlug(string slug, CancellationToken cancellationToken) =>
        FromResult(await catalogue.GetMenuItemAsync(slug, cancellationToken));
}
