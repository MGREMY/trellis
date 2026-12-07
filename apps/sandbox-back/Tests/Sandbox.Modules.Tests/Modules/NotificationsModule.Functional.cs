using System.Net;
using System.Text.Json;
using MGremy.Platform.Abstractions.Messaging;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sandbox.Domain;
using Sandbox.Notifications.Contracts;
using Sandbox.Posts.Contracts;
using Sandbox.Modules.Tests.TestInfrastructure;
using Sandbox.Tests.Shared.Containers;

namespace Sandbox.Modules.Tests.Modules;

public sealed partial class NotificationsModuleTests
{
    [Trait(TestCategory.Name, TestCategory.Functional)]
    public sealed class Functional(ContainersFixture containers, SharedApp shared)
    {
        private static CancellationToken Ct => TestContext.Current.CancellationToken;

        [Fact]
        public async Task BlogLife_GoesThroughTheWorkerAndBackToTheBrowser()
        {
            var (app, admin) = await shared.GetAsync(containers);
            var pushed = System.Threading.Channels.Channel.CreateUnbounded<JsonElement>();
            await using var hub = Connect(app, admin.Sub);
            hub.On<JsonElement>("notification", x => pushed.Writer.TryWrite(x));
            await hub.StartAsync(Ct);

            // The event gives a draft to the posts module, the command a notification to the author
            var blogId = await admin.Client.CreateAsync("/blogs", new { name = $"Blog {Guid.NewGuid():N}" }, Ct);
            var created = await ReadAsync("blog-created");
            created.GetProperty("persistent").GetBoolean().ShouldBeTrue();
            var post = default(JsonElement);
            await Eventually.ShouldAsync(async () =>
            {
                var posts = await admin.Client.GetJsonAsync($"/blogs/{blogId}/posts", Ct);
                posts.GetArrayLength().ShouldBe(1);
                post = posts[0];
            });
            (await admin.Client.GetJsonAsync($"/blogs/{blogId}", Ct)).GetProperty("postCount").GetInt32().ShouldBe(1);

            await admin.Client.PostAsync($"/posts/{post.GetProperty("id")}/publish", null, Ct).ShouldBeAsync(HttpStatusCode.OK);
            var published = await ReadAsync("post-published");

            var id = published.GetProperty("id").GetGuid();
            await admin.Client.PutAsync($"/notifications/{id}/read", null, Ct).ShouldBeAsync(HttpStatusCode.NoContent);
            var stored = (await admin.Client.GetJsonAsync("/notifications", Ct)).EnumerateArray()
                .Single(x => x.GetProperty("id").GetGuid() == id);
            stored.GetProperty("isRead").GetBoolean().ShouldBeTrue();

            // The other tests create blogs too
            async Task<JsonElement> ReadAsync(string type)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(20));
                await foreach (var notification in pushed.Reader.ReadAllAsync(timeout.Token))
                    if (notification.GetProperty("type").GetString() == type
                        && notification.GetProperty("payload").GetProperty("blogId").GetGuid() == blogId)
                        return notification;

                throw new InvalidOperationException("The hub was closed.");
            }
        }

        [Fact]
        public async Task Notification_OfAnotherUser_IsNeitherListedNorRead()
        {
            var (app, admin) = await shared.GetAsync(containers);
            await admin.Client.CreateAsync("/blogs", new { name = $"Blog {Guid.NewGuid():N}" }, Ct);
            var id = Guid.Empty;
            await Eventually.ShouldAsync(async () =>
            {
                var notifications = await admin.Client.GetJsonAsync("/notifications", Ct);
                notifications.GetArrayLength().ShouldBeGreaterThan(0);
                id = notifications[0].GetProperty("id").GetGuid();
            });
            var user = await app.SignInAsync(Ct);

            (await user.Client.GetJsonAsync("/notifications", Ct)).GetArrayLength().ShouldBe(0);
            await user.Client.PutAsync($"/notifications/{id}/read", null, Ct)
                .ShouldBeAsync(HttpStatusCode.NotFound, NotificationsErrors.NotFound);
        }

        [Fact]
        public async Task Hub_Anonymous_IsRefused()
        {
            var (app, _) = await shared.GetAsync(containers);
            await using var hub = Connect(app, sub: null);

            await Should.ThrowAsync<InvalidOperationException>(() => hub.StartAsync(Ct));
        }

        [Fact]
        public async Task Purges_DeleteOnlyWhatIsTooOld()
        {
            await using var app = await SandboxApp.StartAsync(containers);
            var admin = await app.SignInAsync(Ct);
            await Eventually.ShouldAsync(async () => (await admin.Client.GetPermissionsAsync(Ct)).ShouldNotBeEmpty());
            var blogId = await admin.Client.CreateAsync("/blogs", new { name = "Purged" }, Ct);
            await using var scope = app.WorkerServices.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await Eventually.ShouldAsync(async () =>
            {
                (await db.Posts.CountAsync(Ct)).ShouldBe(1);
                (await db.Notifications.CountAsync(Ct)).ShouldBe(1);
            });
            var old = DateTimeOffset.UtcNow.AddDays(-100);
            db.Posts.AddRange(
                new() { BlogId = blogId, Title = "Old draft", CreatedAt = old },
                new() { BlogId = blogId, Title = "Old post", CreatedAt = old, PublishedAt = old });
            db.Notifications.AddRange(NewNotification("read", old), NewNotification("unread", null));
            var bus = scope.ServiceProvider.GetRequiredService<IMessageBus>();
            await bus.SendAsync(new PurgeDrafts(), Ct);
            await bus.SendAsync(new PurgeNotifications(), Ct);
            await db.SaveChangesAsync(Ct);

            await Eventually.ShouldAsync(async () =>
            {
                (await db.Posts.Select(x => x.Title).ToArrayAsync(Ct)).ShouldBe(["Welcome to Purged", "Old post"], ignoreOrder: true);
                (await db.Notifications.Select(x => x.Type).ToArrayAsync(Ct)).ShouldBe(["blog-created", "unread"], ignoreOrder: true);
            });

            Domain.Notifications.Notification NewNotification(string type, DateTimeOffset? readAt)
            {
                return new Domain.Notifications.Notification
                {
                    Id = Guid.CreateVersion7(),
                    UserId = admin.Id,
                    Module = "blogs",
                    Type = type,
                    Payload = JsonSerializer.SerializeToElement(new { }),
                    CreatedAt = old,
                    ReadAt = readAt,
                };
            }
        }

        private static HubConnection Connect(SandboxApp app, string? sub)
        {
            return new HubConnectionBuilder()
                .WithUrl(new Uri(app.Server.BaseAddress, "/notifications/hub"), options =>
                {
                    options.SkipNegotiation = true;
                    options.Transports = HttpTransportType.WebSockets;
                    options.WebSocketFactory = async (context, ct) =>
                    {
                        var client = app.Server.CreateWebSocketClient();
                        if (sub is not null) client.ConfigureRequest = x => x.Headers[TestAuthHandler.Header] = sub;

                        return await client.ConnectAsync(context.Uri, ct);
                    };
                })
                .Build();
        }
    }
}
