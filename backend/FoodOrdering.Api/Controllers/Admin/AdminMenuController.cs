using FoodOrdering.Api.Common;
using FoodOrdering.Application.Admin.Catalogue;
using FoodOrdering.Application.Common.Images;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoodOrdering.Api.Controllers.Admin;

/// <summary>Manage dishes. Admin only.</summary>
[Route(ApiRoutes.V1 + "/admin")]
[Authorize(Policy = AuthPolicies.Admin)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AdminMenuController(IAdminCatalogueService catalogue) : ApiControllerBase
{
    /// <summary>All dishes, including unavailable ones and those in hidden categories.</summary>
    [HttpGet("menu-items")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminMenuItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminMenuItemDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] int? categoryId, CancellationToken cancellationToken) =>
        Ok(await catalogue.GetMenuItemsAsync(new AdminMenuQuery(search, categoryId), cancellationToken));

    [HttpGet("menu-items/{id:int}")]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminMenuItemDto>> Get(int id, CancellationToken cancellationToken) =>
        FromResult(await catalogue.GetMenuItemAsync(id, cancellationToken));

    /// <summary>Add a dish. The URL slug is generated from the name.</summary>
    [HttpPost("menu-items")]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdminMenuItemDto>> Create(SaveMenuItemRequest request, CancellationToken cancellationToken)
    {
        var result = await catalogue.CreateMenuItemAsync(request, cancellationToken);
        if (result.IsFailure) return ProblemFor(result.Error);
        return CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>Update a dish's details. The slug does not change, so existing links keep working.</summary>
    [HttpPut("menu-items/{id:int}")]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminMenuItemDto>> Update(int id, SaveMenuItemRequest request, CancellationToken cancellationToken) =>
        FromResult(await catalogue.UpdateMenuItemAsync(id, request, cancellationToken));

    /// <summary>Mark a dish available or sold out.</summary>
    [HttpPatch("menu-items/{id:int}/availability")]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminMenuItemDto>> SetAvailability(int id, SetAvailabilityRequest request, CancellationToken cancellationToken) =>
        FromResult(await catalogue.SetAvailabilityAsync(id, request.IsAvailable, cancellationToken));

    /// <summary>Upload or replace the dish's picture (JPEG, PNG or WebP, up to 2 MB). Send as multipart/form-data with field "file".</summary>
    [HttpPost("menu-items/{id:int}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ImageFormat.MaxBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImageFormat.MaxBytes + 64 * 1024)]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminMenuItemDto>> UploadImage(int id, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null) return ProblemFor(AdminCatalogueErrors.ImageEmpty);
        await using var stream = file.OpenReadStream();
        return FromResult(await catalogue.UploadImageAsync(id, stream, file.Length, cancellationToken));
    }

    /// <summary>Remove the dish's picture.</summary>
    [HttpDelete("menu-items/{id:int}/image")]
    [ProducesResponseType(typeof(AdminMenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdminMenuItemDto>> RemoveImage(int id, CancellationToken cancellationToken) =>
        FromResult(await catalogue.RemoveImageAsync(id, cancellationToken));

    /// <summary>All categories (including hidden ones), for the dish form.</summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminCategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminCategoryDto>>> GetCategories(CancellationToken cancellationToken) =>
        Ok(await catalogue.GetCategoriesAsync(cancellationToken));

    /// <summary>All option groups (spice level, portion size, add-ons…), for the dish form.</summary>
    [HttpGet("option-groups")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminOptionGroupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminOptionGroupDto>>> GetOptionGroups(CancellationToken cancellationToken) =>
        Ok(await catalogue.GetOptionGroupsAsync(cancellationToken));
}
