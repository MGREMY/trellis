using System.Net;
using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Sandbox.Host.Gateway.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Host.Gateway.Tests.Extension.Configuration;

public sealed partial class ReverseProxyConfigurationTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    [Collection(GatewayCollection.Name)]
    public sealed class Functional(ContainersFixture containers, GatewayFactory factory)
        : GatewayFunctionalTest(containers, factory)
    {
        // ClientWebSocket needs one for HTTP/2, and it must live as long as the socket
        private static readonly HttpMessageInvoker WebSocketInvoker = new(new SocketsHttpHandler { UseCookies = false });

        // ---- Routes ---------------------------------------------------------------------------------------------

        [Fact]
        public async Task Api_Anonymous_Returns401WithoutCallingTheApi()
        {
            using var response = await CreateClient().GetAsync("/api/users", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task Api_WithSession_ForwardsWithoutTheApiPrefix()
        {
            var client = await CreateClientAsync(TestSession.Create());

            using var response = await client.GetAsync("/api/users/42?api-version=1.0", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var request = Api.Requests.ShouldHaveSingleItem();
            request.Path.ShouldBe("/users/42?api-version=1.0");
            request.Header("X-Forwarded-Prefix").ShouldBe("/api");
            request.Header("X-Forwarded-Proto").ShouldBe("https");
        }

        [Theory]
        [InlineData("/api/scalar/", "/scalar/")]
        [InlineData("/api/openapi/v1.json", "/openapi/v1.json")]
        public async Task ApiDocumentation_Anonymous_IsForwarded(string path, string expectedPath)
        {
            using var response = await CreateClient().GetAsync(path, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var request = Api.Requests.ShouldHaveSingleItem();
            request.Path.ShouldBe(expectedPath);
            request.Header("X-Forwarded-Prefix").ShouldBe("/api");
            request.Header("Authorization").ShouldBeNull();
        }

        [Fact]
        public async Task Front_Anonymous_IsForwardedWithItsPath()
        {
            using var response = await CreateClient().GetAsync("/app/products/1", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Front.Requests.ShouldHaveSingleItem().Path.ShouldBe("/app/products/1");
            Api.Requests.ShouldBeEmpty();
        }
        
        [Fact]
        public async Task Front_WithoutTrailingSlash_RedirectsToTheFrontHome()
        {
            using var response = await CreateClient().GetAsync("/app?tab=1", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            response.Headers.Location.ShouldBe(new Uri("/app/?tab=1", UriKind.Relative));
            Front.Requests.ShouldBeEmpty();
        }

        // ---- CSRF -----------------------------------------------------------------------------------------------

        [Theory]
        [InlineData("POST")]
        [InlineData("PUT")]
        [InlineData("PATCH")]
        [InlineData("DELETE")]
        public async Task UnsafeMethod_SessionWithoutCsrfToken_Returns403WithoutCallingTheApi(string method)
        {
            var client = await CreateClientAsync(TestSession.Create());

            using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/users"), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            await ReadProblemWithCodeAsync(response, GatewayConstant.Csrf.InvalidCode);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task UnsafeMethod_SessionWithInvalidCsrfToken_Returns403()
        {
            var client = (await CreateClientAsync(TestSession.Create())).WithCsrfHeader("forged-token");

            using var response = await client.DeleteAsync("/api/users/42", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            await ReadProblemWithCodeAsync(response, GatewayConstant.Csrf.InvalidCode);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task UnsafeMethod_CsrfTokenOfAnotherSession_Returns403()
        {
            var other = await (await CreateClientAsync(TestSession.Create())).WithCsrfTokenAsync(Ct);
            var token = other.DefaultRequestHeaders.GetValues(GatewayConstant.Csrf.HeaderName).Single();
            var client = (await CreateClientAsync(TestSession.Create())).WithCsrfHeader(token);

            using var response = await client.DeleteAsync("/api/users/42", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task UnsafeMethod_SessionWithCsrfToken_IsForwarded()
        {
            var client = await (await CreateClientAsync(TestSession.Create())).WithCsrfTokenAsync(Ct);

            using var response = await client.DeleteAsync("/api/users/42", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Api.Requests.ShouldHaveSingleItem().Method.ShouldBe("DELETE");
        }

        [Theory]
        [InlineData("GET")]
        [InlineData("HEAD")]
        [InlineData("QUERY")]
        public async Task SafeMethod_SessionWithoutCsrfToken_IsForwarded(string method)
        {
            var client = await CreateClientAsync(TestSession.Create());

            using var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/api/users"), Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Api.Requests.ShouldHaveSingleItem().Method.ShouldBe(method);
        }

        [Fact]
        public async Task UnsafeMethod_BearerWithoutCsrfToken_IsForwarded()
        {
            var token = IdentityProvider.CreateAccessToken("bearer-user");
            var client = CreateClient().WithBearer(token);

            using var response = await client.DeleteAsync("/api/users/42", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Api.Requests.ShouldHaveSingleItem().Method.ShouldBe("DELETE");
        }

        // ---- WebSocket ------------------------------------------------------------------------------------------

        [Fact]
        public async Task WebSocket_SessionOfTheSameOrigin_ReachesTheApiWithTheBearerAndNoCookie()
        {
            await using var gateway = StartKestrelGateway();
            var cookie = await SignInCookieAsync(gateway);

            using var socket = await ConnectWebSocketAsync(gateway, cookie, origin: gateway.PublicOrigin);

            socket.State.ShouldBe(WebSocketState.Open);
            (await ReceiveTextAsync(socket)).ShouldBe("backend");
            var request = Api.Requests.ShouldHaveSingleItem();
            request.Method.ShouldBe("GET");
            request.Path.ShouldBe("/notifications/hub");
            request.Header("Authorization").ShouldNotBeNull().ShouldStartWith("Bearer access-");
            request.Header("Cookie").ShouldBeNull();
        }

        [Theory]
        [InlineData("https://evil.example")]
        [InlineData("https://127.0.0.1")]
        [InlineData("null")]
        public async Task WebSocket_SessionOfAnotherOrigin_Returns403WithoutCallingTheApi(string origin)
        {
            await using var gateway = StartKestrelGateway();
            var cookie = await SignInCookieAsync(gateway);

            var exception = await Should.ThrowAsync<WebSocketException>(
                ConnectWebSocketAsync(gateway, cookie, origin));

            exception.Message.ShouldContain("403");
            Api.Requests.ShouldBeEmpty();
        }

        // What a browser uses when it reaches Kestrel over HTTPS: the handshake is a CONNECT, not a GET
        [Fact]
        public async Task WebSocketOverHttp2_SessionOfTheSameOrigin_ReachesTheApi()
        {
            await using var gateway = StartKestrelGateway(HttpProtocols.Http2);
            var cookie = await SignInCookieAsync(gateway);

            using var socket = await ConnectWebSocketAsync(gateway, cookie, origin: gateway.PublicOrigin);

            (await ReceiveTextAsync(socket)).ShouldBe("backend");
            Api.Requests.ShouldHaveSingleItem().Path.ShouldBe("/notifications/hub");
        }

        [Fact]
        public async Task WebSocketOverHttp2_SessionOfAnotherOrigin_IsRefusedWithoutCallingTheApi()
        {
            await using var gateway = StartKestrelGateway(HttpProtocols.Http2);
            var cookie = await SignInCookieAsync(gateway);

            await Should.ThrowAsync<WebSocketException>(ConnectWebSocketAsync(gateway, cookie, "https://evil.example"));

            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task Post_WithAnUpgradeHeaderAndNoCsrfToken_Returns403WithoutCallingTheApi()
        {
            var client = await CreateClientAsync(TestSession.Create());
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users");
            request.Headers.TryAddWithoutValidation("Upgrade", "websocket");

            using var response = await client.SendAsync(request, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task WebSocket_BearerOfAnotherOrigin_IsForwarded()
        {
            await using var gateway = StartKestrelGateway();
            var token = IdentityProvider.CreateAccessToken("bearer-user");

            using var socket = await ConnectWebSocketAsync(gateway, cookie: null, origin: "https://evil.example", bearer: token);

            socket.State.ShouldBe(WebSocketState.Open);
            Api.Requests.ShouldHaveSingleItem().Path.ShouldBe("/notifications/hub");
        }

        // ---- Token unavailable ----------------------------------------------------------------------------------

        [Fact]
        public async Task Api_ExpiredTokenAndIdentityProviderUnreachable_Returns502WithoutCallingTheApi()
        {
            var client = await CreateClientAsync(TestSession.Create().ExpiringIn(TimeSpan.FromMinutes(-1)));
            IdentityProvider.RefreshUnreachable();

            using var response = await client.GetAsync("/api/users", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.BadGateway);
            Api.Requests.ShouldBeEmpty();
        }

        [Fact]
        public async Task Front_ExpiredTokenAndIdentityProviderUnreachable_IsForwarded()
        {
            var client = await CreateClientAsync(TestSession.Create().ExpiringIn(TimeSpan.FromMinutes(-1)));
            IdentityProvider.RefreshUnreachable();

            using var response = await client.GetAsync("/app/", Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            Front.Requests.ShouldHaveSingleItem();
        }

        // YARP upgrades a connection through IHttpUpgradeFeature, which the in-memory TestServer does not provide: the
        // WebSocket tests run the same Gateway on Kestrel
        private KestrelGateway StartKestrelGateway(HttpProtocols protocols = HttpProtocols.Http1)
        {
            var factory = Factory.WithWebHostBuilder(_ => { });
            factory.UseKestrel(options => options.ConfigureEndpointDefaults(x => x.Protocols = protocols));
            factory.StartServer();

            return new KestrelGateway(factory, protocols is HttpProtocols.Http2 ? HttpVersion.Version20 : HttpVersion.Version11);
        }

        private static async Task<string> SignInCookieAsync(KestrelGateway gateway)
        {
            using var client = new HttpClient
            {
                BaseAddress = new Uri(gateway.Origin),
                DefaultRequestVersion = gateway.Version,
                DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact,
            };

            return await client.SignInCookieAsync(TestSession.Create(), Ct);
        }

        private static async Task<WebSocket> ConnectWebSocketAsync(
            KestrelGateway gateway, string? cookie, string origin, string? bearer = null)
        {
            var socket = new ClientWebSocket();
            socket.Options.HttpVersion = gateway.Version;
            socket.Options.HttpVersionPolicy = HttpVersionPolicy.RequestVersionExact;
            // Behind a TLS terminator, as in production: antiforgery refuses a cookie policy "Always" over plain HTTP
            socket.Options.SetRequestHeader("X-Forwarded-Proto", "https");
            socket.Options.SetRequestHeader("Origin", origin);
            if (cookie is not null)
                socket.Options.SetRequestHeader("Cookie", cookie);
            if (bearer is not null)
                socket.Options.SetRequestHeader("Authorization", $"Bearer {bearer}");

            try
            {
                await socket.ConnectAsync(new Uri($"{gateway.Origin.Replace("http", "ws")}/api/notifications/hub"), WebSocketInvoker, Ct);
            }
            catch
            {
                socket.Dispose();
                throw;
            }

            return socket;
        }

        private static async Task<string> ReceiveTextAsync(WebSocket socket)
        {
            var buffer = new byte[64];
            var result = await socket.ReceiveAsync(buffer, Ct);

            return Encoding.UTF8.GetString(buffer, 0, result.Count);
        }

        private sealed class KestrelGateway(WebApplicationFactory<Program> factory, Version version) : IAsyncDisposable
        {
            public Version Version => version;

            public string Origin { get; } = factory.ClientOptions.BaseAddress.GetLeftPart(UriPartial.Authority);

            /// <summary>The origin of the pages of the Gateway, as the browser sees it (HTTPS).</summary>
            public string PublicOrigin => Origin.Replace("http://", "https://");

            public ValueTask DisposeAsync() => factory.DisposeAsync();
        }
    }
}
