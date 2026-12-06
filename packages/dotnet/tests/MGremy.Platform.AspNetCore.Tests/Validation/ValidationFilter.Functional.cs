using System.Net;
using System.Text.Json;
using FluentValidation;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MGremy.Platform.AspNetCore.Tests.Validation;

public sealed partial class ValidationFilterTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Post_ValidRequest_ReachesTheEndpoint()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "abc", email = "a@b.c", age = 30, items = new[] { new { qty = 1 } } });

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Post_InvalidRequest_Returns400WithTheValidationFailedCode()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "", email = "a@b.c", age = 30 });

            var problem = await response.ReadProblemAsync(HttpStatusCode.BadRequest);
            problem.GetProperty("code").GetString().ShouldBe("validation_failed");
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
        }

        [Fact]
        public async Task Post_MissingValue_GivesTheRequiredCodeAtItsPointerWithoutParams()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "", email = "a@b.c", age = 30 });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/name");
            error.Code.ShouldBe("required");
            error.Params.ShouldBeNull();
        }

        [Fact]
        public async Task Post_TooLongValue_GivesTheLimitOfTheRule()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "toolong", email = "a@b.c", age = 30 });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/name");
            error.Code.ShouldBe("max_length");
            error.Params.ShouldNotBeNull().GetProperty("maxLength").GetInt32().ShouldBe(5);
            // The value the caller sent, and the length it has, describe the request and not the rule
            error.Params.Value.EnumerateObject().Count().ShouldBe(1);
        }

        [Fact]
        public async Task Post_ValueOutsideARange_GivesBothBounds()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "abc", email = "a@b.c", age = 10 });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/age");
            error.Code.ShouldBe("between");
            error.Params.ShouldNotBeNull().GetProperty("from").GetInt32().ShouldBe(18);
            error.Params.Value.GetProperty("to").GetInt32().ShouldBe(65);
        }

        [Fact]
        public async Task Post_InvalidEmail_GivesTheEmailCode()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "abc", email = "nope", age = 30 });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/email");
            error.Code.ShouldBe("invalid_email");
            error.Params.ShouldBeNull();
        }

        [Fact]
        public async Task Post_InvalidItemOfACollection_PointsToItsIndex()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(
                api, "/alpha/things", new { name = "abc", email = "a@b.c", age = 30, items = new[] { new { qty = 1 }, new { qty = 0 } } });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/items/1/qty");
            error.Code.ShouldBe("greater_than");
            error.Params.ShouldNotBeNull().GetProperty("comparisonValue").GetInt32().ShouldBe(0);
        }

        [Fact]
        public async Task Post_CustomErrorCode_IsKeptAsIs()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "taken", email = "a@b.c", age = 30 });

            var error = (await ErrorsAsync(response)).ShouldHaveSingleItem();
            error.Pointer.ShouldBe("/name");
            error.Code.ShouldBe("alpha.name_taken");
            error.Params.ShouldBeNull();
        }

        [Fact]
        public async Task Post_RuleOnTheWholeRequest_PointsToTheEmptyPointerWithTheGenericCode()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "forbidden", email = "a@b.c", age = 30 });

            var errors = await ErrorsAsync(response);
            errors.ShouldContain(x => x.Pointer == string.Empty && x.Code == "invalid");
        }

        [Fact]
        public async Task Post_SeveralInvalidValues_ReportsEachOne()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "", email = "nope", age = 10 });

            (await ErrorsAsync(response)).Select(x => x.Pointer).ShouldBe(["/name", "/email", "/age"], ignoreOrder: true);
        }

        [Fact]
        public async Task Post_ProblemWithoutMessages_NeverEchoesTheSubmittedValues()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/things", new { name = "secret-value", email = "a@b.c", age = 30 });

            (await response.Content.ReadAsStringAsync(Ct)).ShouldNotContain("secret-value");
        }

        [Fact]
        public async Task Post_RequestWithoutValidator_IsNotValidated()
        {
            await using var api = await StartAsync();

            using var response = await PostAsync(api, "/alpha/free", new { name = "" });

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Post_ValidatorRegisteredByTheApplication_IsUsedInsteadOfTheOneNextToTheEndpoint()
        {
            await using var api = await TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"),
                configureBuilder: b => b.Services.TryAddSingleton<IValidator<RegisteredThing>>(
                    NameMustBeOk()));

            using var empty = await PostAsync(api, "/alpha/registered", new { name = "" });
            using var ok = await PostAsync(api, "/alpha/registered", new { name = "ok" });

            // The validator next to the endpoint (not empty) would have accepted "other"
            using var other = await PostAsync(api, "/alpha/registered", new { name = "other" });
            empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
            other.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Start_RequestWithSeveralValidators_RefusesAndNamesThem()
        {
            var exception = await TestApi.StartExpectingFailureAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapPost("/ambiguous", (AmbiguousThing request) => "x").HasApiVersion(1.0)),
                TestApi.Enabled("alpha"));

            exception.ShouldBeOfType<InvalidOperationException>().Message
                .ShouldContainAll(nameof(AmbiguousThing), nameof(AmbiguousThingValidator), nameof(OtherAmbiguousThingValidator));
        }

        private static InlineValidator<RegisteredThing> NameMustBeOk()
        {
            var validator = new InlineValidator<RegisteredThing>();
            validator.RuleFor(x => x.Name).Equal("ok");

            return validator;
        }

        private static Task<HttpResponseMessage> PostAsync(TestApi api, string url, object body)
        {
            var request = api.Client.Request(HttpMethod.Post, url, Guid.NewGuid());
            request.Content = JsonContent.Create(body);

            return api.Client.SendAsync(request, Ct);
        }

        private static async Task<ErrorBody[]> ErrorsAsync(HttpResponseMessage response)
        {
            var problem = await response.ReadProblemAsync(HttpStatusCode.BadRequest);
            problem.GetProperty("code").GetString().ShouldBe("validation_failed");

            return problem.GetProperty("errors").EnumerateArray()
                .Select(x => new ErrorBody(
                    x.GetProperty("pointer").GetString()!,
                    x.GetProperty("code").GetString()!,
                    x.TryGetProperty("params", out var @params) && @params.ValueKind is JsonValueKind.Object ? @params : null))
                .ToArray();
        }

        private static Task<TestApi> StartAsync()
        {
            return TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
        }

        private sealed record ErrorBody(string Pointer, string Code, JsonElement? Params);
    }
}
