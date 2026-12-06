using MGremy.Platform.Abstractions.Errors;
using MGremy.Platform.Abstractions.Services;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.Data;

/// <summary>
///     Optimistic concurrency on entities with a <c>uint Version</c> property configured with <c>IsRowVersion()</c>.
/// </summary>
public static class VersionedSaveExtensions
{
    private const string VersionProperty = "Version";

    extension(DbContext context)
    {
        /// <summary>
        ///     Saves the changes of the context, unless the entity was modified since the caller read it.
        /// </summary>
        /// <typeparam name="TEntity">The type of the entity.</typeparam>
        /// <param name="entity">The modified entity, tracked by the context.</param>
        /// <param name="version">The version the caller read, sent back with its request.</param>
        /// <param name="ct">The cancellation token.</param>
        /// <returns>
        ///     A success, or a conflict with the code <see cref="PlatformErrors.ConcurrencyConflict" />; nothing is saved then.
        /// </returns>
        public async Task<ServiceResponse> SaveVersionedAsync<TEntity>(
            TEntity entity,
            uint version,
            CancellationToken ct = default)
            where TEntity : class
        {
            context.Entry(entity).Property<uint>(VersionProperty).OriginalValue = version;

            try
            {
                await context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return ServiceErrorResponse.Conflict(PlatformErrors.ConcurrencyConflict);
            }

            return new ServiceSuccessResponse();
        }
    }
}
