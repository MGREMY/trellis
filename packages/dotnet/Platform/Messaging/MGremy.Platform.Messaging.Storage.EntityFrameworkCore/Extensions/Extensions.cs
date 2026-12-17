using MGremy.Platform.Messaging.Abstractions;
using MGremy.Platform.Messaging.Abstractions.Storage;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Entities;
using MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Stores;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MGremy.Platform.Messaging.Storage.EntityFrameworkCore.Extensions;

/// <summary>
///     Puts the outbox and the inbox of the messaging in the DbContext of the application.
/// </summary>
public static class Extensions
{
    extension(ModelBuilder modelBuilder)
    {
        /// <summary>
        ///     Adds the outbox and inbox tables to the model, so that the migrations of the application create them.
        ///     Call it from <c>OnModelCreating</c> of the DbContext given to <c>UseEntityFrameworkCore</c>.
        /// </summary>
        /// <param name="configure">Changes the schema or the prefix of the tables.</param>
        /// <returns>The model builder.</returns>
        /// <example>
        ///     <code>
        /// protected override void OnModelCreating(ModelBuilder modelBuilder)
        /// {
        ///     modelBuilder.AddMessagingTables(o => o.Schema = "messaging");
        /// }
        ///     </code>
        /// </example>
        public ModelBuilder AddMessagingTables(Action<MessagingTablesOption>? configure = null)
        {
            var option = new MessagingTablesOption();
            configure?.Invoke(option);

            ArgumentException.ThrowIfNullOrWhiteSpace(option.TablePrefix, nameof(option.TablePrefix));

            modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration(option));
            modelBuilder.ApplyConfiguration(new InboxMessageConfiguration(option));

            return modelBuilder;
        }
    }

    extension(IMessagingBuilder messaging)
    {
        /// <summary>
        ///     Stores the outbox and the inbox in <typeparamref name="TDbContext" />: a message is saved in the same
        ///     transaction as the data of the application. Its <c>OnModelCreating</c> calls <c>AddMessagingTables</c>.
        /// </summary>
        /// <typeparam name="TDbContext">The DbContext of the application.</typeparam>
        /// <param name="configure">Changes what becomes of a message once it is sent.</param>
        /// <returns>The messaging builder.</returns>
        public IMessagingBuilder UseEntityFrameworkCore<TDbContext>(
            Action<EntityFrameworkCoreStorageOption>? configure = null)
            where TDbContext : DbContext
        {
            var option = new EntityFrameworkCoreStorageOption();
            configure?.Invoke(option);

            messaging.Services.AddSingleton(Options.Create(option));
            messaging.Services.AddScoped<IOutboxStore, OutboxStore<TDbContext>>();
            messaging.Services.AddScoped<IInboxStore, InboxStore<TDbContext>>();

            return messaging;
        }
    }
}
