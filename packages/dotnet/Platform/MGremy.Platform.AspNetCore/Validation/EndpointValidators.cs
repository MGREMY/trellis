using System.Collections.Concurrent;
using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.AspNetCore.Validation;

/// <summary>
///     Finds the validator of a request: the one registered by the application, or the one declared next to the endpoint.
///     The endpoints of a module are mapped once the services are built, so they cannot register their validators.
/// </summary>
internal sealed class EndpointValidators
{
    private readonly IServiceProviderIsService _isService;
    private readonly ConcurrentDictionary<Assembly, ILookup<Type, Type>> _validators = new();

    public EndpointValidators(IServiceProviderIsService isService)
    {
        _isService = isService;
    }

    public Func<IServiceProvider, IValidator>? Find(Type requestType, Assembly endpointAssembly)
    {
        var serviceType = typeof(IValidator<>).MakeGenericType(requestType);

        if (_isService.IsService(serviceType))
            return services => (IValidator)services.GetRequiredService(serviceType);

        var validators = _validators.GetOrAdd(endpointAssembly, assembly => AssemblyScanner
            .FindValidatorsInAssembly(assembly, includeInternalTypes: true)
            .ToLookup(x => x.InterfaceType, x => x.ValidatorType));

        switch (validators[serviceType].ToArray())
        {
            case []:
                return null;
            case [var validatorType]:
                var factory = ActivatorUtilities.CreateFactory(validatorType, []);
                return services => (IValidator)factory(services, []);
            case var types:
                throw new InvalidOperationException(
                    $"'{requestType}' has several validators ({string.Join(", ", types.Select(x => x.Name))}): register the one to use.");
        }
    }
}
