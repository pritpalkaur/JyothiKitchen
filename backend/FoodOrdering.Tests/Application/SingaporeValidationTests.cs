using FluentValidation;
using FoodOrdering.Application.Common.Validation;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class SingaporeValidationTests
{
    private sealed record Contact(string? Phone, string? PostalCode);

    private sealed class ContactValidator : AbstractValidator<Contact>
    {
        public ContactValidator()
        {
            RuleFor(x => x.Phone).SingaporePhoneNumber();
            RuleFor(x => x.PostalCode).SingaporePostalCode();
        }
    }

    [Fact]
    public void ValidValues_Pass() =>
        new ContactValidator().Validate(new Contact("9123 4567", " 560123 ")).IsValid.ShouldBeTrue();

    [Fact]
    public void InvalidValues_ReportStableErrorCodes()
    {
        var result = new ContactValidator().Validate(new Contact("1234", "ABC123"));

        result.Errors.Select(e => e.ErrorCode).ShouldBe(["invalid_phone", "invalid_postal_code"], ignoreOrder: true);
    }
}
