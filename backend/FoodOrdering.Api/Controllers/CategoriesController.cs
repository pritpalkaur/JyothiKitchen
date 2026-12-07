using FoodOrdering.Api.Common;
using FoodOrdering.Application.Catalogue;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers;

[Route(ApiRoutes.V1 + "/categories")]
public sealed class CategoriesController(ICatalogueService catalogue) : ApiControllerBase
{
    /// <summary>Menu categories in display order, with the number of available dishes in each.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await catalogue.GetCategoriesAsync(cancellationToken));
}
