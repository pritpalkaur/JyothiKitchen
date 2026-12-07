using FluentValidation;
using FoodOrdering.Api.Common;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Validation;
using FoodOrdering.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Tests.Api;

public sealed record SampleAddressRequest(string? Name, string? Phone, SampleAddress? Address);
public sealed record SampleAddress(string? PostalCode);

public sealed class SampleAddressRequestValidator : AbstractValidator<SampleAddressRequest>
{
    public SampleAddressRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
        RuleFor(x => x.Phone).SingaporePhoneNumber();
        RuleFor(x => x.Address!.PostalCode).SingaporePostalCode().When(x => x.Address is not null);
    }
}

[Route("_test")]
public sealed class TestEndpointsController : ApiControllerBase
{
    [HttpGet("domain-error")]
    public IActionResult DomainError() => throw new DomainException("Cash on delivery is only available for delivery orders.");

    [HttpGet("concurrency")]
    public IActionResult Concurrency() => throw new DbUpdateConcurrencyException("row changed");

    [HttpGet("crash")]
    public IActionResult Crash() => throw new InvalidOperationException("SECRET connection string leaked");

    [HttpGet("result-error")]
    public IActionResult ResultError() => FromResult(Result.Failure(Error.Conflict("slot_full", "That time slot is full.")));

    [HttpPost("validate")]
    public IActionResult Validate(SampleAddressRequest request) => Ok(request);
}
