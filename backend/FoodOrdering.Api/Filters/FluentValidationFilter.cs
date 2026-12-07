using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FoodOrdering.Api.Filters;

/// <summary>
/// Runs the registered FluentValidation validator for every action argument and
/// returns a 400 ValidationProblemDetails (camelCase field names) when invalid.
/// </summary>
public sealed class FluentValidationFilter(IServiceProvider services, ProblemDetailsFactory problemDetailsFactory)
    : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var errors = new ModelStateDictionary();

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null) continue;

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            if (services.GetService(validatorType) is not IValidator validator) continue;

            var result = await validator.ValidateAsync(
                new ValidationContext<object>(argument), context.HttpContext.RequestAborted);

            foreach (var failure in result.Errors)
                errors.AddModelError(ToCamelCasePath(failure.PropertyName), failure.ErrorMessage);
        }

        if (errors.ErrorCount > 0)
        {
            var problem = problemDetailsFactory.CreateValidationProblemDetails(
                context.HttpContext, errors, StatusCodes.Status400BadRequest,
                title: "One or more validation errors occurred.");
            problem.Extensions["code"] = "validation_failed";
            context.Result = new BadRequestObjectResult(problem);
            return;
        }

        await next();
    }

    /// <summary>"Address.PostalCode" → "address.postalCode", "Items[0].Quantity" → "items[0].quantity".</summary>
    internal static string ToCamelCasePath(string path) =>
        string.Join('.', path.Split('.').Select(p => p.Length == 0 ? p : char.ToLowerInvariant(p[0]) + p[1..]));
}
