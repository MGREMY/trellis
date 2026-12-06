using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace MGremy.Platform.AspNetCore.Validation;

/// <summary>
///     Endpoint filter validating every handler argument that has a validator. The factory inspects each endpoint once,
///     when it is built, and adds nothing to an endpoint without validator.
/// </summary>
internal static class ValidationFilter
{
    public static EndpointFilterDelegate Create(EndpointFilterFactoryContext context, EndpointFilterDelegate next)
    {
        var validators = context.ApplicationServices.GetRequiredService<EndpointValidators>();

        var arguments = context.MethodInfo.GetParameters()
            .Select((parameter, index) => (
                Index: index,
                GetValidator: validators.Find(parameter.ParameterType, context.MethodInfo.Module.Assembly)))
            .Where(x => x.GetValidator is not null)
            .ToArray();

        if (arguments is []) return next;

        return async invocationContext =>
        {
            var httpContext = invocationContext.HttpContext;

            foreach (var (index, getValidator) in arguments)
            {
                if (invocationContext.Arguments[index] is not { } argument) continue;

                var result = await getValidator!(httpContext.RequestServices)
                    .ValidateAsync(new ValidationContext<object>(argument), httpContext.RequestAborted);

                if (!result.IsValid) return ValidationProblem.Create(result.Errors);
            }

            return await next(invocationContext);
        };
    }
}
