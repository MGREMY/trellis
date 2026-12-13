using System.Diagnostics.CodeAnalysis;

namespace MGremy.Platform.Abstractions.Modules;

/// <summary>
///     Gives access to a service of a module that may be inactive.
/// </summary>
public interface IOptionalService
{
    /// <summary>Gets the service when its module is active.</summary>
    /// <typeparam name="T">The service contract, declared in the abstractions of the optional module.</typeparam>
    /// <param name="service">The service, or <c>null</c> when its module is not active.</param>
    /// <returns><c>true</c> when the service is available.</returns>
    bool TryGet<T>([NotNullWhen(true)] out T? service);
}
