using FoodOrdering.Application.Common.Results;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class ResultTests
{
    [Fact]
    public void Success_HasValue_AndNoError()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        Should.Throw<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Failure_HasError_AndNoValue()
    {
        Result<int> result = Error.NotFound("x", "missing");

        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        Should.Throw<InvalidOperationException>(() => result.Value);
    }
}
