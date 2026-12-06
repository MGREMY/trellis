using System.Net;
using MGremy.Platform.Abstractions.Errors;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

namespace MGremy.Platform.AspNetCore.Tests.Errors;

public sealed partial class ConcurrencyExceptionHandlerTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        [Fact]
        public async Task Get_ConcurrencyExceptionLeftByAService_Returns409WithItsCode()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/concurrency");

            var problem = await response.ReadProblemAsync(HttpStatusCode.Conflict);
            problem.GetProperty("code").GetString().ShouldBe(PlatformErrors.ConcurrencyConflict);
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        }

        [Theory]
        [InlineData("Production")]
        [InlineData("Development")]
        public async Task Get_UnexpectedException_Returns500WithoutDetails(string environment)
        {
            await using var api = await TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"),
                environment);

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/unexpected");

            var problem = await response.ReadProblemAsync(HttpStatusCode.InternalServerError);
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
            var body = problem.GetRawText();
            body.ShouldNotContain(AlphaEndpoints.UnexpectedDetail);
            body.ShouldNotContain(nameof(InvalidOperationException));
            problem.TryGetProperty("detail", out _).ShouldBeFalse();
        }

        private static Task<TestApi> StartAsync()
        {
            return TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }
    }
}
