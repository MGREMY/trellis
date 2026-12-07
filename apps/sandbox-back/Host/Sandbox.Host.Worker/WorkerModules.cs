using MGremy.Platform.Modules;
using Microsoft.Extensions.Hosting;
using Sandbox.Blogs.Abstractions;
using Sandbox.Blogs.Services;
using Sandbox.Notifications.Abstractions;
using Sandbox.Notifications.Consumers;
using Sandbox.Notifications.Services;
using Sandbox.Posts.Abstractions;
using Sandbox.Posts.Consumers;
using Sandbox.Posts.Services;
using Sandbox.Roles.Abstractions;
using Sandbox.Roles.Consumers;
using Sandbox.Roles.Services;
using Sandbox.Users.Abstractions;
using Sandbox.Users.Services;

namespace Sandbox.Host.Worker;

public static class WorkerModules
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>Declares the same modules as the API, with their consumers instead of their endpoints.</summary>
        public IHostApplicationBuilder AddWorkerModules()
        {
            return builder.AddModules(modules => modules
                .Core<UsersModuleDefinition>((s, _) => s.AddUsersServices())
                .Core<RolesModuleDefinition>((s, _) => s.AddRolesServices(), c => c.AddRolesConsumers())
                .Core<NotificationsModuleDefinition>(
                    (s, configuration) => s.AddNotificationsServices(configuration),
                    c => c.AddNotificationsConsumers())
                .Module<BlogsModuleDefinition>((s, _) => s.AddBlogsServices())
                .Module<PostsModuleDefinition>(
                    (s, configuration) => s.AddPostsServices(configuration),
                    c => c.AddPostsConsumers()));
        }
    }
}
