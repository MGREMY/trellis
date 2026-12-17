using Microsoft.AspNetCore.Authorization;

namespace MGremy.Platform.AspNetCore.Authorization;

internal sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;
