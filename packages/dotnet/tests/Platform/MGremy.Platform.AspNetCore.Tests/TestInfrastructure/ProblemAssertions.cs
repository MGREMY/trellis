using System.Net;
using System.Text.Json;

namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

public static class ProblemAssertions
{
    /// <summary>Reads a response that must be a problem of the given status, written as JSON.</summary>
    public static async Task<JsonElement> ReadProblemAsync(this HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        problem.GetProperty("status").GetInt32().ShouldBe((int)status);

        return problem;
    }
}
