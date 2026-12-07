using MGremy.Platform.Abstractions.Messaging;
using Sandbox.Users.Contracts;

namespace Sandbox.Roles.Consumers;

public static class RolesConsumersExtensions
{
    extension(IConsumersBuilder consumers)
    {
        public IConsumersBuilder AddRolesConsumers()
        {
            return consumers
                .Handle<UserCreated, UserCreatedHandler>()
                .Handle<UserDeleted, UserDeletedHandler>();
        }
    }
}
