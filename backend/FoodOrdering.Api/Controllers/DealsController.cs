using FoodOrdering.Api.Common;
using FoodOrdering.Application.Catalogue;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers;

[Route(ApiRoutes.V1 + "/deals")]
public sealed class DealsController(ICatalogueService catalogue) : ApiControllerBase
{
    /// <summary>Deals and combos available right now.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DealSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DealSummaryDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await catalogue.GetDealsAsync(cancellationToken));

    /// <summary>A deal with its slots and the dishes eligible for each slot.</summary>
    /// <param name="slug">Deal slug, e.g. "curry-night-for-two".</param>
    /// <param name="cancellationToken">Request cancellation.</param>
    /// <response code="200">The deal.</response>
    /// <response code="404">No such deal, or it is not currently available.</response>
    [HttpGet("{slug:maxlength(170)}")]
    [ProducesResponseType(typeof(DealDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DealDetailDto>> GetBySlug(string slug, CancellationToken cancellationToken) =>
        FromResult(await catalogue.GetDealAsync(slug, cancellationToken));
}
