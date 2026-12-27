using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using Seedysoft.BlazorWebApp.Client.Models;
using System.Security.Claims;
using System.Text.Json;

namespace Seedysoft.BlazorWebApp.Client.Pages;

public partial class IdentityAdmin : IDisposable
{
    private bool _isLoading = true;
    private bool _isSaving;
    private string? _loadError;
    private string? _operationError;
    private string? _message;
    private string _activeTab = "users";
    private Guid? _currentUserId;
    private RoleEditor? _roleEditor;
    private UserEditor? _userEditor;

    private List<AppRoleRecord> Roles { get; set; } = [];
    private List<AppUserRecord> Users { get; set; } = [];

    protected override async Task OnInitializedAsync()
    {
        AuthenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;

        AuthenticationState state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        SetCurrentUserId(state);

        await LoadAsync();
    }

    private async void OnAuthenticationStateChanged(Task<AuthenticationState> task)
    {
        AuthenticationState state = await task;
        await InvokeAsync(async () =>
        {
            SetCurrentUserId(state);
            await LoadAsync();
        });
    }

    private void SetCurrentUserId(AuthenticationState state)
    {
        _currentUserId = Guid.TryParse(state.User.FindFirstValue(ClaimTypes.NameIdentifier), out Guid userId)
            ? userId
            : null;
    }

    public void Dispose()
    {
        AuthenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        GC.SuppressFinalize(this);
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        _loadError = null;

        try
        {
            using HttpResponseMessage rolesResponse = await Http.GetAsync(ApiUri("roles"));
            _ = await EnsureSuccessAsync(rolesResponse);
            List<AppRoleRecord> roles = await rolesResponse.Content.ReadFromJsonAsync<List<AppRoleRecord>>()
                ?? throw new JsonException("The roles response was empty.");

            using HttpResponseMessage usersResponse = await Http.GetAsync(ApiUri("users"));
            _ = await EnsureSuccessAsync(usersResponse);
            List<AppUserRecord> users = await usersResponse.Content.ReadFromJsonAsync<List<AppUserRecord>>()
                ?? throw new JsonException("The users response was empty.");

            Roles = roles;
            Users = users;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            Logger.LogError(exception, "Unable to load identity administration data.");
            _loadError = GetSafeErrorMessage(exception, "Identity records could not be loaded. Please try again.");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void SelectTab(string tab)
    {
        _activeTab = tab;
        _operationError = null;
        _message = null;
    }

    private void ShowUsers() => SelectTab("users");
    private void ShowRoles() => SelectTab("roles");

    private void BeginCreateRole()
    {
        _roleEditor = new RoleEditor();
        _operationError = null;
        _message = null;
    }

    private void BeginEditRole(AppRoleRecord role)
    {
        _roleEditor = new RoleEditor { Id = role.Id, Name = role.Name };
        _operationError = null;
        _message = null;
    }

    private void CancelRoleEdit() => _roleEditor = null;

    private async Task SaveRoleAsync()
    {
        RoleEditor? editor = _roleEditor;
        if (editor is null)
            return;

        await RunOperationAsync(async () =>
        {
            string route = editor.Id is Guid id ? $"roles/{id}" : "roles";
            using HttpResponseMessage response = editor.Id is null
                ? await Http.PostAsJsonAsync(ApiUri(route), new CreateAppRoleRequest(editor.Name))
                : await Http.PutAsJsonAsync(ApiUri(route), new UpdateAppRoleRequest(editor.Name));
            _ = await EnsureSuccessAsync(response);
            _roleEditor = null;
            _message = editor.Id is null ? "Role created." : "Role updated.";
            await RefreshAsync();
        }, "Unable to save the role.");
    }

    private async Task DeleteRoleAsync(AppRoleRecord role)
    {
        if (!await ConfirmAsync($"Delete the role '{role.Name}'? Roles assigned to users cannot be deleted."))
            return;

        await RunOperationAsync(async () =>
        {
            using HttpResponseMessage response = await Http.DeleteAsync(ApiUri($"roles/{role.Id}"));
            _ = await EnsureSuccessAsync(response);
            _message = $"Role '{role.Name}' deleted.";
            await RefreshAsync();
        }, $"Unable to delete role '{role.Name}'.");
    }

    private void BeginCreateUser()
    {
        _userEditor = new UserEditor();
        _operationError = null;
        _message = null;
        _activeTab = "users";
    }

    private void BeginEditUser(AppUserRecord user)
    {
        _userEditor = new UserEditor
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber ?? string.Empty,
            Roles = new HashSet<string>(user.Roles, StringComparer.OrdinalIgnoreCase),
        };
        _operationError = null;
        _message = null;
        _activeTab = "users";
    }

    private void CancelUserEdit() => _userEditor = null;

    private void ToggleUserRole(string roleName, ChangeEventArgs args)
    {
        if (_userEditor is null)
            return;

        _ = args.Value is true ? _userEditor.Roles.Add(roleName) : _userEditor.Roles.Remove(roleName);
    }

    private async Task SaveUserAsync()
    {
        UserEditor? editor = _userEditor;
        if (editor is null)
            return;

        await RunOperationAsync(async () =>
        {
            IReadOnlyList<string> roles = [.. editor.Roles.Order(StringComparer.OrdinalIgnoreCase)];
            using HttpResponseMessage response = editor.Id is Guid id
                ? await Http.PutAsJsonAsync(ApiUri($"users/{id}"), new UpdateAppUserRequest(
                    editor.UserName,
                    editor.Email,
                    string.IsNullOrWhiteSpace(editor.Password) ? null : editor.Password,
                    NullIfWhiteSpace(editor.PhoneNumber),
                    roles))
                : await Http.PostAsJsonAsync(ApiUri("users"), new CreateAppUserRequest(
                    editor.UserName,
                    editor.Email,
                    editor.Password,
                    NullIfWhiteSpace(editor.PhoneNumber),
                    roles));
            _ = await EnsureSuccessAsync(response);
            _userEditor = null;
            _message = editor.Id is null ? "User created." : "User updated.";
            await RefreshAsync();
        }, "Unable to save the user.");
    }

    private async Task DeleteUserAsync(AppUserRecord user)
    {
        if (!await ConfirmAsync($"Delete user '{user.UserName}'? This cannot be undone."))
            return;

        await RunOperationAsync(async () =>
        {
            using HttpResponseMessage response = await Http.DeleteAsync(ApiUri($"users/{user.Id}"));
            _ = await EnsureSuccessAsync(response);
            _message = $"User '{user.UserName}' deleted.";
            await RefreshAsync();
        }, $"Unable to delete user '{user.UserName}'.");
    }

    private async Task<bool> ConfirmAsync(string message)
    {
        try
        {
            return await JsRuntime.InvokeAsync<bool>("confirm", message);
        }
        catch (JSDisconnectedException exception)
        {
            Logger.LogDebug(exception, "Unable to display confirmation while the circuit is disconnected.");
            return false;
        }
        catch (JSException exception)
        {
            Logger.LogError(exception, "Unable to display confirmation.");
            _operationError = "Unable to display the confirmation. Please try again.";
            return false;
        }
    }

    private async Task RunOperationAsync(Func<Task> operation, string fallbackMessage)
    {
        _isSaving = true;
        _operationError = null;
        _message = null;

        try
        {
            await operation();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            Logger.LogError(exception, "Identity administration operation failed.");
            _operationError = GetSafeErrorMessage(exception, fallbackMessage);
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async Task RefreshAsync()
    {
        using HttpResponseMessage rolesResponse = await Http.GetAsync(ApiUri("roles"));
        _ = await EnsureSuccessAsync(rolesResponse);
        Roles = await rolesResponse.Content.ReadFromJsonAsync<List<AppRoleRecord>>()
            ?? throw new JsonException("The roles response was empty.");

        using HttpResponseMessage usersResponse = await Http.GetAsync(ApiUri("users"));
        _ = await EnsureSuccessAsync(usersResponse);
        Users = await usersResponse.Content.ReadFromJsonAsync<List<AppUserRecord>>()
            ?? throw new JsonException("The users response was empty.");
    }

    private static async Task<HttpResponseMessage> EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return response;

        string detail = await ReadErrorDetailAsync(response);
        throw new HttpRequestException(detail, null, response.StatusCode);
    }

    private static async Task<string> ReadErrorDetailAsync(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync();
        if (body.Length > 0)
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                JsonElement root = document.RootElement;
                foreach (string propertyName in new[] { "error", "detail", "title" })
                {
                    if (root.TryGetProperty(propertyName, out JsonElement value) && value.ValueKind == JsonValueKind.String)
                        return $"{(int)response.StatusCode} {response.ReasonPhrase}: {value.GetString()}";
                }

                if (root.TryGetProperty("errors", out JsonElement errors) && errors.ValueKind == JsonValueKind.Array)
                    return $"{(int)response.StatusCode} {response.ReasonPhrase}: {string.Join(" ", errors.EnumerateArray().Select(static error => error.GetString()))}";
            }
            catch (JsonException)
            {
                // Non-JSON error bodies are reported using the status code below.
            }
        }

        return $"Request failed: {(int)response.StatusCode} {response.ReasonPhrase}.";
    }

    private static string GetSafeErrorMessage(Exception exception, string fallbackMessage) =>
        exception is HttpRequestException { StatusCode: not null } httpException
            ? httpException.Message
            : fallbackMessage;

    private Uri ApiUri(string path) => new(new Uri(Navigation.BaseUri), $"api/admin/{path}");

    private static string? NullIfWhiteSpace(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static bool IsAdminRole(string roleName) => string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase);

    private sealed class RoleEditor
    {
        public Guid? Id { get; init; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class UserEditor
    {
        public Guid? Id { get; init; }
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public HashSet<string> Roles { get; set; } = [with(StringComparer.OrdinalIgnoreCase)];
    }
}
