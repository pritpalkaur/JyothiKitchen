using FoodOrdering.Api.Common;
using FoodOrdering.Application.Ordering;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FoodOrdering.Api.Controllers;

/// <summary>Guest checkout. All prices are calculated on the server from the current menu.</summary>
[Route(ApiRoutes.V1 + "/orders")]
public sealed class OrdersController(ICheckoutService checkout) : ApiControllerBase
{
    /// <summary>Price a cart: line prices, delivery fee, GST, and anything that would stop the order (closed, sold out, below minimum).</summary>
    /// <remarks>Lines that can't be ordered are returned with a <c>problem</c> and left out of the totals.</remarks>
    /// <response code="200">The quote; check <c>canPlaceOrder</c> and <c>issues</c>.</response>
    /// <response code="400">Malformed cart.</response>
    [HttpPost("quote")]
    [ProducesResponseType(typeof(QuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<QuoteDto>> Quote(QuoteRequest request, CancellationToken cancellationToken) =>
        FromResult(await checkout.QuoteAsync(request, cancellationToken));

    /// <summary>Place an order. Delivery is paid cash on delivery; pickup is paid at the counter.</summary>
    /// <response code="201">Order placed; <c>Location</c> points at the confirmation.</response>
    /// <response code="400">Invalid contact, address or cart.</response>
    /// <response code="409"><c>price_changed</c>: the server total differs from <c>expectedTotal</c>; get a new quote.</response>
    /// <response code="422"><c>order_not_placeable</c>: store closed, item sold out, below the delivery minimum…</response>
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Checkout)]
    [ProducesResponseType(typeof(OrderConfirmationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderConfirmationDto>> Place(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var result = await checkout.PlaceOrderAsync(request, cancellationToken);
        if (result.IsFailure) return ProblemFor(result.Error);
        return CreatedAtAction(nameof(Get), new { publicId = result.Value.PublicId }, result.Value);
    }

    /// <summary>Order confirmation and status, by the order's private link id.</summary>
    [HttpGet("{publicId:guid}")]
    [ProducesResponseType(typeof(OrderConfirmationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderConfirmationDto>> Get(Guid publicId, CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        return FromResult(await checkout.GetOrderAsync(publicId, cancellationToken));
    }
}
