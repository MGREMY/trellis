using System.Diagnostics.CodeAnalysis;

namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     Gives access to a service of a module that may be inactive.
/// </summary>
/// <typeparam name="T">The service contract, declared by the optional module.</typeparam>
public interface IOptionalService<T>
    where T : class
{
    /// <summary>Gets a value indicating whether the module declaring <typeparamref name="T" /> is active.</summary>
    bool IsActive { get; }

    /// <summary>Gets the service when its module is active.</summary>
    /// <param name="service">The service, or <c>null</c> when its module is not active.</param>
    /// <returns><c>true</c> when the service is available.</returns>
    bool TryGet([NotNullWhen(true)] out T? service);
}
