using System.Security.Claims;
using System.Text.Encodings.Web;
using MGremy.Platform.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

/// <summary>The identity of a test request, set by the headers of <see cref="TestClientExtensions" />.</summary>
public static class TestHeaders
{
    /// <summary>Present: the request is authenticated.</summary>
    public const string Authenticated = "X-Test-Authenticated";

    /// <summary>The identifier of the user in the application; absent: the application does not know the caller.</summary>
    public const string UserId = "X-Test-User-Id";

    /// <summary>The permissions of the user, separated by commas.</summary>
    public const string Permissions = "X-Test-Permissions";
}

public static class TestClientExtensions
{
    extension(HttpClient client)
    {
        /// <summary>Creates a request message sent as an authenticated user.</summary>
        public HttpRequestMessage Request(
            HttpMethod method,
            string url,
            Guid? userId = null,
            string[]? permissions = null,
            bool authenticated = true)
        {
            var request = new HttpRequestMessage(method, url);

            if (authenticated)
                request.Headers.Add(TestHeaders.Authenticated, "true");
            if (userId is { } id)
                request.Headers.Add(TestHeaders.UserId, id.ToString());
            if (permissions is not null)
                request.Headers.Add(TestHeaders.Permissions, string.Join(',', permissions));

            return request;
        }

        /// <summary>Sends a GET as a user known to the application.</summary>
        public Task<HttpResponseMessage> GetAsUserAsync(string url, string[]? permissions = null, Guid? userId = null)
        {
            return client.SendAsync(client.Request(HttpMethod.Get, url, userId ?? Guid.NewGuid(), permissions), TestContext.Current.CancellationToken);
        }
    }
}

internal sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.ContainsKey(TestHeaders.Authenticated))
            return Task.FromResult(AuthenticateResult.NoResult());

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "test")], SchemeName);

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

/// <summary>Counts what the application is asked, to check that a request loads its user once.</summary>
public sealed class TestUserCalls
{
    public int GetIdCalls { get; set; }
    public int GetPermissionsCalls { get; set; }
}

internal sealed class TestCurrentUser(IHttpContextAccessor accessor, TestUserCalls calls) : ICurrentUser
{
    public Task<Guid?> GetIdAsync(CancellationToken ct = default)
    {
        calls.GetIdCalls++;

        return Task.FromResult(Guid.TryParse(accessor.HttpContext?.Request.Headers[TestHeaders.UserId], out var id) ? (Guid?)id : null);
    }

    public Task<IReadOnlySet<string>> GetPermissionsAsync(CancellationToken ct = default)
    {
        calls.GetPermissionsCalls++;
        var header = accessor.HttpContext?.Request.Headers[TestHeaders.Permissions].ToString() ?? string.Empty;

        return Task.FromResult<IReadOnlySet<string>>(header.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet());
    }
}
