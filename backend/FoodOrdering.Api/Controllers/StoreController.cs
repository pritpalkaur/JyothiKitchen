using FoodOrdering.Api.Common;
using FoodOrdering.Application.Store;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers;

[Route(ApiRoutes.V1 + "/store")]
public sealed class StoreController(IStoreService storeService) : ApiControllerBase
{
    /// <summary>Outlet details, delivery fees, opening hours and whether the store is open now.</summary>
    /// <response code="200">Store information.</response>
    /// <response code="404">Store settings have not been configured.</response>
    [HttpGet]
    [ProducesResponseType(typeof(StoreInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StoreInfoDto>> Get(CancellationToken cancellationToken) =>
        FromResult(await storeService.GetAsync(cancellationToken));
}
