using AdAgent.App.Models;
using Microsoft.AspNetCore.Components;

namespace AdAgent.App.Services;

// Keeps track of the logged-in user. Screens use @inject AuthService Auth.
public class AuthService
{
    private readonly ApiClient _api;
    private readonly NavigationManager _nav;

    public AuthService(ApiClient api, NavigationManager nav)
    {
        _api = api;
        _nav = nav;
    }

    public UserInfo? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser != null;
    public bool IsAdmin => CurrentUser?.Roles.Contains("Admin") == true;

    // Raised whenever the user logs in, logs out or the profile is reloaded (layout + nav menu listen to it).
    public event Action? OnChange;

    // Call first in every protected screen. Returns false (and goes to /login) when not logged in.
    public async Task<bool> EnsureLoggedInAsync()
    {
        if (CurrentUser != null) return true;
        try
        {
            CurrentUser = await _api.GetAsync<UserInfo>("api/account/profile");
        }
        catch (ApiException)
        {
            CurrentUser = null;
        }

        if (CurrentUser == null)
        {
            _nav.NavigateTo("/login");
            return false;
        }

        OnChange?.Invoke();
        return true;
    }

    // Reloads the profile, e.g. after the user changes their name.
    public async Task RefreshAsync()
    {
        CurrentUser = null;
        await EnsureLoggedInAsync();
    }

    public async Task<UserInfo?> LoginAsync(string email, string password, bool rememberMe)
    {
        var result = await _api.PostAsync<LoginResult>("api/account/login", new { email, password, rememberMe });
        CurrentUser = result?.User;
        OnChange?.Invoke();
        return CurrentUser;
    }

    public async Task<UserInfo?> RegisterAsync(string fullName, string email, string password, string confirmPassword)
    {
        CurrentUser = await _api.PostAsync<UserInfo>("api/account/register",
            new { fullName, email, password, confirmPassword });
        OnChange?.Invoke();
        return CurrentUser;
    }

    public async Task LogoutAsync()
    {
        try
        {
            await _api.PostAsync("api/account/logout", new { });
        }
        catch (ApiException)
        {
            // already logged out on the server - ignore
        }
        CurrentUser = null;
        OnChange?.Invoke();
        _nav.NavigateTo("/login");
    }
}
