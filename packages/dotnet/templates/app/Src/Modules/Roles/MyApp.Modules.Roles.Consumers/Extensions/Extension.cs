using MGremy.Platform.Abstractions.Modules;
using MGremy.Platform.Messaging.Abstractions.Extensions;
using MyApp.Modules.Roles.Consumers.Handlers;
using MyApp.Modules.Users.Contracts;

namespace MyApp.Modules.Roles.Consumers.Extensions;

public static class Extension
{
    extension(IModuleBuilder roles)
    {
        /// <summary>Register the handlers of the messages the module receives.</summary>
        public IModuleBuilder AddRolesConsumers()
        {
            return roles.AddConsumers(consumers => consumers
                .Handle<UserCreated, UserCreatedHandler>(UsersModule.Id)
                .Handle<UserDeleted, UserDeletedHandler>(UsersModule.Id));
        }
    }
}
