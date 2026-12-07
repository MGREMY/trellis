namespace Sandbox.Roles.Abstractions;

/// <param name="Active">False when no active module defines the permission.</param>
public sealed record RolePermissionServiceResponse(string Key, bool Granted, bool Active);
