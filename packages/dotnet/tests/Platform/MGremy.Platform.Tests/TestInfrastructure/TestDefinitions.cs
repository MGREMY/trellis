using MGremy.Platform.Abstractions.Modules;

namespace MGremy.Platform.Tests.TestInfrastructure;

// Definitions need a parameterless constructor (the platform creates them), so each module is a class

public abstract class StubDefinition : IModuleDefinition
{
    public abstract string Id { get; }
    public virtual IReadOnlyList<string> Requires => [];
    public virtual IReadOnlyList<string> Optional => [];
    public virtual IReadOnlyList<string> Permissions => [];
}

public sealed class AlphaDefinition : StubDefinition
{
    public override string Id => "alpha";
    public override IReadOnlyList<string> Permissions => ["alpha:read", "alpha:write"];
}

public sealed class BetaDefinition : StubDefinition
{
    public override string Id => "beta";
    public override IReadOnlyList<string> Requires => ["alpha"];
}

public sealed class GammaDefinition : StubDefinition
{
    public override string Id => "gamma";
    public override IReadOnlyList<string> Optional => ["alpha"];
}

public sealed class AlphaTwinDefinition : StubDefinition
{
    public override string Id => "alpha";
}

public sealed class BlogPostsDefinition : StubDefinition
{
    public override string Id => "blog-posts";
}

public sealed class BlogpostsDefinition : StubDefinition
{
    public override string Id => "blogposts";
}

public sealed class UpperCaseIdDefinition : StubDefinition
{
    public override string Id => "Bad_Id";
}

public sealed class DigitFirstIdDefinition : StubDefinition
{
    public override string Id => "1st";
}

public sealed class LineBreakIdDefinition : StubDefinition
{
    public override string Id => "alpha\n";
}

public sealed class ModulesIdDefinition : StubDefinition
{
    public override string Id => "modules";
}

public sealed class HealthIdDefinition : StubDefinition
{
    public override string Id => "health";
}

public sealed class RequiresGhostDefinition : StubDefinition
{
    public override string Id => "needs-ghost";
    public override IReadOnlyList<string> Requires => ["ghost"];
    public override IReadOnlyList<string> Optional => ["phantom"];
}

public sealed class CoreOneDefinition : StubDefinition
{
    public override string Id => "core-one";
}

public sealed class RequiresCoreDefinition : StubDefinition
{
    public override string Id => "needs-core";
    public override IReadOnlyList<string> Requires => ["core-one"];
}

public sealed class OptionalCoreDefinition : StubDefinition
{
    public override string Id => "likes-core";
    public override IReadOnlyList<string> Optional => ["core-one"];
}

public sealed class WrongPermissionsDefinition : StubDefinition
{
    public override string Id => "perms";
    public override IReadOnlyList<string> Permissions => ["other:read", "perms:", "permsread", "perms:ok"];
}
