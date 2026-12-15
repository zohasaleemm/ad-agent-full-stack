namespace AdAgent.App.Models;

// The logged-in user (GET api/account/profile).
public class UserInfo
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
}

// For dropdowns of campaigns, platforms and categories.
public class LookupItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

// Response of POST api/account/login.
public class LoginResult
{
    public UserInfo? User { get; set; }
    public string? RedirectTo { get; set; }
}
