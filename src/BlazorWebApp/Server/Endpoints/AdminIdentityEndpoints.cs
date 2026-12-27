using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Seedysoft.BlazorWebApp.Server.Endpoints;

internal static class AdminIdentityEndpoints
{
    public static void MapAdminIdentityEndpoints(this WebApplication app)
    {
        RouteGroupBuilder admin = app.MapGroup("/api/admin")
            .RequireAuthorization(static policy => policy.RequireRole(Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin));

        RouteGroupBuilder roles = admin.MapGroup("/roles");
        _ = roles.MapGet(string.Empty, GetRolesAsync).WithSummary("List application roles");
        _ = roles.MapGet("/{id:guid}", GetRoleAsync).WithSummary("Get an application role");
        _ = roles.MapPost(string.Empty, CreateRoleAsync).WithSummary("Create an application role");
        _ = roles.MapPut("/{id:guid}", UpdateRoleAsync).WithSummary("Update an application role");
        _ = roles.MapDelete("/{id:guid}", DeleteRoleAsync).WithSummary("Delete an application role");

        RouteGroupBuilder users = admin.MapGroup("/users");
        _ = users.MapGet(string.Empty, GetUsersAsync).WithSummary("List application users");
        _ = users.MapGet("/{id:guid}", GetUserAsync).WithSummary("Get an application user");
        _ = users.MapPost(string.Empty, CreateUserAsync).WithSummary("Create an application user");
        _ = users.MapPut("/{id:guid}", UpdateUserAsync).WithSummary("Update an application user");
        _ = users.MapDelete("/{id:guid}", DeleteUserAsync).WithSummary("Delete an application user");
    }

    private static async Task<IResult> GetRolesAsync(RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager, CancellationToken cancellationToken)
    {
        List<AppRoleResponse> roles = await roleManager.Roles
            .AsNoTracking()
            .OrderBy(static role => role.Name)
            .Select(static role => new AppRoleResponse(role.Id, role.Name!))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(roles);
    }

    private static async Task<IResult> GetRoleAsync(Guid id, RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        Libs.Infrastructure.Identity.Entities.AppRole? role = await roleManager.FindByIdAsync(id.ToString());
        return role is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(ToRoleResponse(role));
    }

    private static async Task<IResult> CreateRoleAsync(CreateAppRoleRequest request, RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return TypedResults.BadRequest(new { error = "Role name is required." });

        Libs.Infrastructure.Identity.Entities.AppRole role = new() { Name = request.Name.Trim() };
        IdentityResult result = await roleManager.CreateAsync(role);
        return result.Succeeded
            ? TypedResults.Created($"/api/admin/roles/{role.Id}", ToRoleResponse(role))
            : IdentityFailure(result);
    }

    private static async Task<IResult> UpdateRoleAsync(Guid id, UpdateAppRoleRequest request, RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        Libs.Infrastructure.Identity.Entities.AppRole? role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return TypedResults.NotFound();

        if (string.IsNullOrWhiteSpace(request.Name))
            return TypedResults.BadRequest(new { error = "Role name is required." });

        string updatedName = request.Name.Trim();
        if (string.Equals(role.Name, Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(role.Name, updatedName, StringComparison.OrdinalIgnoreCase))
        {
            return TypedResults.Conflict(new { error = "The Admin role cannot be renamed." });
        }

        role.Name = updatedName;
        IdentityResult result = await roleManager.UpdateAsync(role);

        return result.Succeeded
            ? TypedResults.Ok(ToRoleResponse(role))
            : IdentityFailure(result);
    }

    private static async Task<IResult> DeleteRoleAsync(
        Guid id,
        RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager,
        UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager)
    {
        Libs.Infrastructure.Identity.Entities.AppRole? role = await roleManager.FindByIdAsync(id.ToString());
        if (role is null)
            return TypedResults.NotFound();

        if (string.Equals(role.Name, Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin, StringComparison.OrdinalIgnoreCase))
            return TypedResults.Conflict(new { error = "The Admin role cannot be deleted." });

        if (!string.IsNullOrEmpty(role.Name) && (await userManager.GetUsersInRoleAsync(role.Name)).Count > 0)
            return TypedResults.Conflict(new { error = "A role assigned to users cannot be deleted." });

        IdentityResult result = await roleManager.DeleteAsync(role);

        return result.Succeeded
            ? TypedResults.NoContent()
            : IdentityFailure(result);
    }

    private static async Task<IResult> GetUsersAsync(UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager, CancellationToken cancellationToken)
    {
        List<Libs.Infrastructure.Identity.Entities.AppUser> users = await userManager.Users
            .AsNoTracking()
            .OrderBy(static user => user.UserName)
            .ToListAsync(cancellationToken);

        List<AppUserResponse> responses = [];
        foreach (Libs.Infrastructure.Identity.Entities.AppUser user in users)
            responses.Add(await ToUserResponseAsync(user, userManager));

        return TypedResults.Ok(responses);
    }

    private static async Task<IResult> GetUserAsync(Guid id, UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager)
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await userManager.FindByIdAsync(id.ToString());

        return user is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(await ToUserResponseAsync(user, userManager));
    }

    private static async Task<IResult> CreateUserAsync(
        CreateAppUserRequest request,
        UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager,
        RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        if (string.IsNullOrWhiteSpace(request.UserName)
            || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrEmpty(request.Password)
            || request.Roles is null)
        {
            return TypedResults.BadRequest(new { error = "Username, email, password, and roles are required." });
        }

        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not null)
            return TypedResults.Conflict(new { error = "Email is already in use." });

        string[] requestedRoles = NormalizeRoleNames(request.Roles);
        if (requestedRoles.Length != request.Roles.Count)
            return TypedResults.BadRequest(new { error = "Role names must be non-empty and unique." });

        string[] validatedRoles = await ResolveRolesAsync(requestedRoles, roleManager);
        if (validatedRoles.Length != requestedRoles.Length)
            return TypedResults.BadRequest(new { error = "One or more requested roles do not exist." });

        Libs.Infrastructure.Identity.Entities.AppUser user = new() { PhoneNumber = request.PhoneNumber };
        IdentityResult userNameResult = await userManager.SetUserNameAsync(user, request.UserName.Trim());
        IdentityResult emailResult = await userManager.SetEmailAsync(user, request.Email.Trim());
        if (!userNameResult.Succeeded || !emailResult.Succeeded)
            return IdentityFailure(userNameResult.Succeeded ? emailResult : userNameResult);

        IdentityResult createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return IdentityFailure(createResult);

        if (validatedRoles.Length > 0)
        {
            IdentityResult roleResult = await userManager.AddToRolesAsync(user, validatedRoles);
            if (!roleResult.Succeeded)
            {
                IdentityResult cleanupResult = await userManager.DeleteAsync(user);
                return cleanupResult.Succeeded
                    ? IdentityFailure(roleResult)
                    : TypedResults.Problem("The user was created but could not be assigned roles or rolled back.");
            }
        }

        return TypedResults.Created($"/api/admin/users/{user.Id}", await ToUserResponseAsync(user, userManager));
    }

    private static async Task<IResult> UpdateUserAsync(
        Guid id,
        UpdateAppUserRequest request,
        UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager,
        RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return TypedResults.NotFound();

        if (string.IsNullOrWhiteSpace(request.UserName)
            || string.IsNullOrWhiteSpace(request.Email)
            || request.Roles is null
            || (request.Password is not null && request.Password.Length == 0))
        {
            return TypedResults.BadRequest(new { error = "Username, email, and roles are required; password must be omitted or non-empty." });
        }

        Libs.Infrastructure.Identity.Entities.AppUser? existingEmailUser = await userManager.FindByEmailAsync(request.Email.Trim());
        if (existingEmailUser is not null && existingEmailUser.Id != user.Id)
            return TypedResults.Conflict(new { error = "Email is already in use." });

        string[] requestedRoles = NormalizeRoleNames(request.Roles);
        if (requestedRoles.Length != request.Roles.Count)
            return TypedResults.BadRequest(new { error = "Role names must be non-empty and unique." });

        string[] validatedRoles = await ResolveRolesAsync(requestedRoles, roleManager);
        if (validatedRoles.Length != requestedRoles.Length)
            return TypedResults.BadRequest(new { error = "One or more requested roles do not exist." });

        IList<string> existingRoles = await userManager.GetRolesAsync(user);
        bool isAdmin = existingRoles.Contains(Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin, StringComparer.OrdinalIgnoreCase);
        bool remainsAdmin = validatedRoles.Contains(Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin, StringComparer.OrdinalIgnoreCase);
        if (isAdmin && !remainsAdmin && await IsLastAdminAsync(userManager, user))
            return TypedResults.Conflict(new { error = "The last administrator cannot be removed from the Admin role." });

        user.UserName = request.UserName.Trim();
        user.Email = request.Email.Trim();
        user.PhoneNumber = request.PhoneNumber;
        IdentityResult updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return IdentityFailure(updateResult);

        if (request.Password is not null)
        {
            string resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
            IdentityResult passwordResult = await userManager.ResetPasswordAsync(user, resetToken, request.Password);
            if (!passwordResult.Succeeded)
                return IdentityFailure(passwordResult);
        }

        IdentityResult rolesResult = await ReplaceRolesAsync(user, existingRoles, validatedRoles, userManager);
        return rolesResult.Succeeded
            ? TypedResults.Ok(await ToUserResponseAsync(user, userManager))
            : IdentityFailure(rolesResult);
    }

    private static async Task<IResult> DeleteUserAsync(
        Guid id,
        ClaimsPrincipal principal,
        UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager)
    {
        Libs.Infrastructure.Identity.Entities.AppUser? user = await userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return TypedResults.NotFound();

        if (userManager.GetUserId(principal) == id.ToString())
            return TypedResults.Conflict(new { error = "You cannot delete your own account while signed in." });

        if ((await userManager.GetRolesAsync(user)).Contains(Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin, StringComparer.OrdinalIgnoreCase)
            && await IsLastAdminAsync(userManager, user))
        {
            return TypedResults.Conflict(new { error = "The last administrator cannot be deleted." });
        }

        IdentityResult result = await userManager.DeleteAsync(user);
        return result.Succeeded
            ? TypedResults.NoContent()
            : IdentityFailure(result);
    }

    private static async Task<IdentityResult> ReplaceRolesAsync(
        Libs.Infrastructure.Identity.Entities.AppUser user,
        IEnumerable<string> currentRoles,
        IEnumerable<string> requestedRoles,
        UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager)
    {
        HashSet<string> requested = new(requestedRoles, StringComparer.OrdinalIgnoreCase);
        string[] rolesToRemove = [.. currentRoles.Where(role => !requested.Contains(role))];
        string[] rolesToAdd = [.. requested.Where(role => !currentRoles.Contains(role, StringComparer.OrdinalIgnoreCase))];

        if (rolesToRemove.Length > 0)
        {
            IdentityResult removeResult = await userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
                return removeResult;
        }

        return rolesToAdd.Length > 0
            ? await userManager.AddToRolesAsync(user, rolesToAdd)
            : IdentityResult.Success;
    }

    private static async Task<string[]> ResolveRolesAsync(IEnumerable<string> roleNames, RoleManager<Libs.Infrastructure.Identity.Entities.AppRole> roleManager)
    {
        List<string> resolved = [];
        foreach (string roleName in roleNames)
        {
            Libs.Infrastructure.Identity.Entities.AppRole? role = await roleManager.FindByNameAsync(roleName);
            if (role?.Name is null)
                return [];

            resolved.Add(role.Name);
        }

        return [.. resolved];
    }

    private static string[] NormalizeRoleNames(IEnumerable<string> roleNames) =>
        [.. roleNames.Select(static roleName => roleName?.Trim() ?? string.Empty)
            .Where(static roleName => roleName.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

    private static async Task<bool> IsLastAdminAsync(UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager, Libs.Infrastructure.Identity.Entities.AppUser user)
    {
        IList<Libs.Infrastructure.Identity.Entities.AppUser> administrators = await userManager.GetUsersInRoleAsync(Libs.Infrastructure.Identity.Entities.AppRole.Names.Admin);
        return administrators.Count == 1 && administrators[0].Id == user.Id;
    }

    private static async Task<AppUserResponse> ToUserResponseAsync(Libs.Infrastructure.Identity.Entities.AppUser user, UserManager<Libs.Infrastructure.Identity.Entities.AppUser> userManager) =>
        new(
            user.Id,
            user.UserName,
            user.Email,
            user.PhoneNumber,
            user.EmailConfirmed,
            [.. await userManager.GetRolesAsync(user)]);

    private static AppRoleResponse ToRoleResponse(Libs.Infrastructure.Identity.Entities.AppRole role) => new(role.Id, role.Name!);

    private static IResult IdentityFailure(IdentityResult result)
    {
        string[] errors = [.. result.Errors.Select(static error => error.Description)];
        bool isConflict = result.Errors.Any(static error => error.Code.StartsWith("Duplicate", StringComparison.Ordinal));
        return isConflict
            ? TypedResults.Conflict(new { errors })
            : TypedResults.BadRequest(new { errors });
    }
}

/// <summary>Application role data returned by the administration API.</summary>
public sealed record AppRoleResponse(Guid Id, string Name);

/// <summary>Application user data returned by the administration API.</summary>
public sealed record AppUserResponse(Guid Id, string? UserName, string? Email, string? PhoneNumber, bool EmailConfirmed, IReadOnlyList<string> Roles);

/// <summary>Role name supplied when creating an application role.</summary>
public sealed record CreateAppRoleRequest(string? Name);

/// <summary>Role name supplied when updating an application role.</summary>
public sealed record UpdateAppRoleRequest(string? Name);

/// <summary>Credentials and roles supplied when creating an application user.</summary>
public sealed record CreateAppUserRequest(string? UserName, string? Email, string? Password, string? PhoneNumber, IReadOnlyList<string>? Roles);

/// <summary>Application user details supplied when updating an application user. Omit Password to keep the current password.</summary>
public sealed record UpdateAppUserRequest(string? UserName, string? Email, string? Password, string? PhoneNumber, IReadOnlyList<string>? Roles);
