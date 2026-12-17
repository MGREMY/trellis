using MGremy.Platform.Abstractions.Services;

namespace MGremy.Platform.Abstractions.Tests.Services;

public sealed partial class ServiceErrorResponseTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed class Unit
    {
        private static readonly IReadOnlyDictionary<string, object?> Params =
            new Dictionary<string, object?> { ["slug"] = "a" };

        [Fact]
        public void NotFound_WithCodeAndParams_CreatesNotFoundError()
        {
            var error = ServiceErrorResponse.NotFound("blogs.not_found", Params);

            var typed = error.Value.ShouldBeOfType<NotFoundError>();
            typed.Code.ShouldBe("blogs.not_found");
            typed.Params.ShouldBe(Params);
        }

        [Fact]
        public void Conflict_WithCode_CreatesConflictErrorWithoutParams()
        {
            var error = ServiceErrorResponse.Conflict("blogs.slug_taken");

            var typed = error.Value.ShouldBeOfType<ConflictError>();
            typed.Code.ShouldBe("blogs.slug_taken");
            typed.Params.ShouldBeNull();
        }

        [Fact]
        public void Forbidden_WithCode_CreatesForbiddenError()
        {
            ServiceErrorResponse.Forbidden("x").Value.ShouldBeOfType<ForbiddenError>().Code.ShouldBe("x");
        }

        [Fact]
        public void Invalid_WithCode_CreatesInvalidError()
        {
            ServiceErrorResponse.Invalid("x").Value.ShouldBeOfType<InvalidError>().Code.ShouldBe("x");
        }

        [Fact]
        public void ServiceResponse_FromError_KeepsTheError()
        {
            ServiceResponse response = ServiceErrorResponse.NotFound("x");

            var error = response.Value.ShouldBeOfType<ServiceErrorResponse>();
            error.Value.ShouldBeOfType<NotFoundError>().Code.ShouldBe("x");
        }

        [Fact]
        public void ServiceResponseOfT_FromValueAndFromError_HoldsEach()
        {
            ServiceResponse<int> success = 3;
            ServiceResponse<int> failure = ServiceErrorResponse.Conflict("x");

            success.Value.ShouldBe(3);
            failure.Value.ShouldBeOfType<ServiceErrorResponse>();
        }
    }
}
