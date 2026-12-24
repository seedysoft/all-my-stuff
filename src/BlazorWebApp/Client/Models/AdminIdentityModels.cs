namespace Seedysoft.BlazorWebApp.Client.Models;

public sealed record AppRoleRecord(Guid Id, string Name);

public sealed record AppUserRecord(
    Guid Id,
    string? UserName,
    string? Email,
    string? PhoneNumber,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles);

public sealed record CreateAppRoleRequest(string? Name);

public sealed record UpdateAppRoleRequest(string? Name);

public sealed record CreateAppUserRequest(
    string? UserName,
    string? Email,
    string? Password,
    string? PhoneNumber,
    IReadOnlyList<string>? Roles);

public sealed record UpdateAppUserRequest(
    string? UserName,
    string? Email,
    string? Password,
    string? PhoneNumber,
    IReadOnlyList<string>? Roles);
