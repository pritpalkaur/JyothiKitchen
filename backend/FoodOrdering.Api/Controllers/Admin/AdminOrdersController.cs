using FoodOrdering.Api.Common;
using FoodOrdering.Application.Admin.Orders;
using FoodOrdering.Application.Common.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers.Admin;

/// <summary>View orders. Admin only.</summary>
[Route(ApiRoutes.V1 + "/admin/orders")]
[Authorize(Policy = AuthPolicies.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminOrdersController(IAdminOrderService orders) : ApiControllerBase
{
    /// <summary>Orders, newest first. Filter by status, type, search text (order number, name, phone) and date range (Singapore dates).</summary>
    /// <remarks>Example: <c>GET /api/v1/admin/orders?status=Placed&amp;from=2026-12-01&amp;page=1&amp;pageSize=20</c></remarks>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AdminOrderSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AdminOrderSummaryDto>>> GetAll([FromQuery] AdminOrderQuery query, CancellationToken cancellationToken) =>
        Ok(await orders.GetOrdersAsync(query, cancellationToken));

    /// <summary>An order with its items, chosen options, delivery details and status timeline.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AdminOrderDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminOrderDetailDto>> Get(int id, CancellationToken cancellationToken) =>
        FromResult(await orders.GetOrderAsync(id, cancellationToken));
}
