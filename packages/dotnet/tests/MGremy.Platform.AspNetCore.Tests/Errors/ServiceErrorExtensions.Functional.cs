using System.Net;
using System.Text.Json;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

namespace MGremy.Platform.AspNetCore.Tests.Errors;

public sealed partial class ServiceErrorExtensionsTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        [Theory]
        [InlineData("not-found", HttpStatusCode.NotFound, "alpha.not_found")]
        [InlineData("conflict", HttpStatusCode.Conflict, "alpha.slug_taken")]
        [InlineData("forbidden", HttpStatusCode.Forbidden, "alpha.not_yours")]
        [InlineData("invalid", HttpStatusCode.BadRequest, "alpha.bad_range")]
        public async Task ToProblem_ServiceError_ReturnsItsStatusCodeAndCode(string kind, HttpStatusCode status, string code)
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync($"/alpha/errors/{kind}");

            var problem = await response.ReadProblemAsync(status);
            problem.GetProperty("code").GetString().ShouldBe(code);
        }

        [Fact]
        public async Task ToProblem_ServiceError_IdentifiesTheOccurrence()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/conflict");

            var problem = await response.ReadProblemAsync(HttpStatusCode.Conflict);
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        }

        [Fact]
        public async Task ToProblem_ErrorWithParams_ReturnsThemWithCamelCaseNames()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/not-found");

            var @params = (await response.ReadProblemAsync(HttpStatusCode.NotFound)).GetProperty("params");
            @params.GetProperty("blogId").GetInt32().ShouldBe(7);
            @params.GetProperty("slug").GetString().ShouldBe("a");
            @params.EnumerateObject().Count().ShouldBe(2);
        }

        [Fact]
        public async Task ToProblem_ErrorWithoutParams_ReturnsNone()
        {
            await using var api = await StartAsync();

            using var response = await api.Client.GetAsUserAsync("/alpha/errors/conflict");

            var problem = await response.ReadProblemAsync(HttpStatusCode.Conflict);
            (!problem.TryGetProperty("params", out var @params) || @params.ValueKind is JsonValueKind.Null).ShouldBeTrue();
        }

        [Theory]
        [InlineData("application/json")]
        [InlineData("application/xml")]
        [InlineData("text/html")]
        public async Task ToProblem_WhateverTheAcceptHeader_StaysJsonWithItsTraceId(string accept)
        {
            await using var api = await StartAsync();
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/errors/forbidden");
            request.Headers.Accept.ParseAdd(accept);

            using var response = await api.Client.SendAsync(request, TestContext.Current.CancellationToken);

            var problem = await response.ReadProblemAsync(HttpStatusCode.Forbidden);
            problem.GetProperty("code").GetString().ShouldBe("alpha.not_yours");
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        }

        private static Task<TestApi> StartAsync()
        {
            return TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }
    }
}
