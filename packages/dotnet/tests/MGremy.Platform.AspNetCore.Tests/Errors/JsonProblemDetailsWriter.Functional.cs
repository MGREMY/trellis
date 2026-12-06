using System.Net;
using MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

namespace MGremy.Platform.AspNetCore.Tests.Errors;

public sealed partial class JsonProblemDetailsWriterTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional
    {
        [Theory]
        [InlineData(null)]
        [InlineData("application/xml")]
        [InlineData("text/plain")]
        public async Task Get_RequestNotAcceptingJson_GetsAJsonProblemWithItsTraceId(string? accept)
        {
            await using var api = await TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
            using var request = api.Client.Request(HttpMethod.Get, "/alpha/unknown");
            if (accept is not null)
                request.Headers.Accept.ParseAdd(accept);

            using var response = await api.Client.SendAsync(request, TestContext.Current.CancellationToken);

            var problem = await response.ReadProblemAsync(HttpStatusCode.NotFound);
            problem.GetProperty("traceId").GetString().ShouldNotBeNullOrEmpty();
            problem.GetProperty("title").GetString().ShouldBe("Not Found");
        }

        [Fact]
        public async Task Get_AnonymousCallerOfAProtectedEndpointAcceptingXml_GetsAJsonProblem()
        {
            await using var api = await TestApi.StartAsync(
                m => m.Module<AlphaDefinition>((_, _) => { }, e => e.MapAlphaEndpoints()),
                TestApi.Enabled("alpha"));
            using var request = new HttpRequestMessage(HttpMethod.Get, "/alpha/ping");
            request.Headers.Accept.ParseAdd("application/xml");

            using var response = await api.Client.SendAsync(request, TestContext.Current.CancellationToken);

            await response.ReadProblemAsync(HttpStatusCode.Unauthorized);
        }
    }
}
