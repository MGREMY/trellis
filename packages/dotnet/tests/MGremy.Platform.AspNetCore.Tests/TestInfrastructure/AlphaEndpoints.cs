using FluentValidation;
using MGremy.Platform.Abstractions.Actors;
using MGremy.Platform.Abstractions.Errors;
using MGremy.Platform.Abstractions.Services;
using MGremy.Platform.AspNetCore.Authorization;
using MGremy.Platform.AspNetCore.Errors;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace MGremy.Platform.AspNetCore.Tests.TestInfrastructure;

public static class AlphaEndpoints
{
    public const string UnexpectedDetail = "secret detail of the failure";

    extension(ModuleEndpointRouteBuilder e)
    {
        // Every endpoint declares its version: an endpoint without one supports no version, not even the default one
        public void MapAlphaEndpoints()
        {
            e.MapGet("/ping", () => "pong").HasApiVersion(1.0);
            e.MapGet("/public", () => "open").AllowAnonymous().HasApiVersion(1.0);
            e.MapGet("/read", () => "read").RequirePermission(AlphaDefinition.Read).HasApiVersion(1.0);
            e.MapPut("/write", () => "write").RequirePermission(AlphaDefinition.Write).HasApiVersion(1.0);

            e.MapGet("/versioned", () => "v1").HasApiVersion(1.0);
            e.MapGet("/versioned", () => "v2").HasApiVersion(2.0);

            if (e.IsActive("beta"))
                e.MapGet("/beta-only", () => "beta only").HasApiVersion(1.0);

            e.MapGet("/errors/not-found", () => ServiceErrorResponse.NotFound("alpha.not_found", new Dictionary<string, object?> { ["BlogId"] = 7, ["slug"] = "a" }).ToProblem()).HasApiVersion(1.0);
            e.MapGet("/errors/conflict", () => ServiceErrorResponse.Conflict("alpha.slug_taken").ToProblem()).HasApiVersion(1.0);
            e.MapGet("/errors/forbidden", () => ServiceErrorResponse.Forbidden("alpha.not_yours").ToProblem()).HasApiVersion(1.0);
            e.MapGet("/errors/invalid", () => ServiceErrorResponse.Invalid("alpha.bad_range", new Dictionary<string, object?> { ["Min"] = 1 }).ToProblem()).HasApiVersion(1.0);
            e.MapGet("/errors/concurrency", IResult () => throw new DbUpdateConcurrencyException("row changed")).HasApiVersion(1.0);
            e.MapGet("/errors/unexpected", IResult () => throw new InvalidOperationException(UnexpectedDetail)).HasApiVersion(1.0);

            e.MapPost("/things", (CreateThing request) => TypedResults.Ok(request.Name)).HasApiVersion(1.0);
            e.MapPost("/registered", (RegisteredThing request) => TypedResults.Ok(request.Name)).HasApiVersion(1.0);
            e.MapPost("/free", (FreeThing request) => TypedResults.Ok(request.Name)).HasApiVersion(1.0);

            e.MapGet("/actor", async (ICurrentActor actor, CancellationToken ct) =>
            {
                var first = await actor.GetAsync(ct);
                var second = await actor.GetAsync(ct);

                return TypedResults.Ok(new ActorBody(Describe(first), ReferenceEquals(first.Value, second.Value)));
            }).AllowAnonymous().HasApiVersion(1.0);
        }
    }

    private static string Describe(Actor actor) => actor switch
    {
        UserActor user => $"user:{user.UserId}",
        SystemActor system => $"system:{system.Name}",
        AnonymousActor => "anonymous",
    };
}

public sealed record ActorBody(string Actor, bool Cached);

public sealed record CreateThing(string? Name, string? Email, int Age, List<ThingItem>? Items);

public sealed record ThingItem(int Qty);

public sealed class CreateThingValidator : AbstractValidator<CreateThing>
{
    public CreateThingValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(5);
        RuleFor(x => x.Name).Must(x => x != "taken").WithErrorCode("alpha.name_taken").WithMessage("taken");
        RuleFor(x => x.Email).EmailAddress();
        RuleFor(x => x.Age).InclusiveBetween(18, 65);
        RuleForEach(x => x.Items).ChildRules(item => item.RuleFor(x => x.Qty).GreaterThan(0));
        RuleFor(x => x).Must(x => x.Name != "forbidden").WithMessage("forbidden");
    }
}

public sealed record RegisteredThing(string? Name);

// The application registers its own validator for this request: it wins over this one
public sealed class RegisteredThingValidator : AbstractValidator<RegisteredThing>
{
    public RegisteredThingValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
    }
}

public sealed record FreeThing(string? Name);

// Two validators for one request: only an endpoint taking it fails, and the application can register the one to use
public sealed record AmbiguousThing(string? Name);

public sealed class AmbiguousThingValidator : AbstractValidator<AmbiguousThing>;

public sealed class OtherAmbiguousThingValidator : AbstractValidator<AmbiguousThing>;
