using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Sandbox.Modules.Tests.TestInfrastructure;

internal static class ClientExtensions
{
    extension(HttpClient client)
    {
        public async Task<string[]> GetPermissionsAsync(CancellationToken ct)
        {
            return (await client.GetFromJsonAsync<string[]>("/roles/me/permissions", ct))!;
        }

        public Task<JsonElement> GetJsonAsync(string path, CancellationToken ct)
        {
            return client.GetFromJsonAsync<JsonElement>(path, ct);
        }

        public Task<HttpResponseMessage> QueryAsync(string path, object body, CancellationToken ct)
        {
            return client.SendAsync(
                new HttpRequestMessage(new HttpMethod("QUERY"), path) { Content = JsonContent.Create(body) }, ct);
        }

        /// <summary>Creates something and gives its id.</summary>
        public async Task<Guid> CreateAsync(string path, object body, CancellationToken ct)
        {
            var response = await client.PostAsJsonAsync(path, body, ct);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            return (await response.Content.ReadFromJsonAsync<IdResponse>(ct))!.Id;
        }

        /// <summary>Gives or removes a permission, an included role or a user of a role.</summary>
        public Task<HttpResponseMessage> SetAsync(string path, bool granted, CancellationToken ct)
        {
            return client.PutAsJsonAsync(path, new { granted }, ct);
        }
    }

    extension(Task<HttpResponseMessage> request)
    {
        public async Task ShouldBeAsync(HttpStatusCode status, string? code = null)
        {
            using var response = await request;
            response.StatusCode.ShouldBe(status);
            if (code is not null)
                (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().ShouldBe(code);
        }
    }
}
