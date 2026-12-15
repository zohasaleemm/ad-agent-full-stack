using System.ComponentModel.DataAnnotations;

namespace AdAgent.App.Models;

// ---------- Login / Register ----------
public class LoginForm
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class RegisterForm
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your password.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

// ---------- Dashboard (GET api/dashboard) ----------
public class CountItem
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class RecentCampaign
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public class DashboardData
{
    public int TotalCampaigns { get; set; }
    public int ActiveCampaigns { get; set; }
    public int TotalVariants { get; set; }
    public int TotalContents { get; set; }
    public int TotalVisualAds { get; set; }
    public int TotalPromotionalMessages { get; set; }
    public int TotalReviews { get; set; }
    public double AverageRating { get; set; }
    public int? TotalUsers { get; set; }
    public List<CountItem> CampaignsByStatus { get; set; } = new();
    public List<CountItem> CampaignsByCategory { get; set; } = new();
    public List<CountItem> ContentByPlatform { get; set; } = new();
    public List<CountItem> CampaignsByCity { get; set; } = new();
    public List<RecentCampaign> RecentCampaigns { get; set; } = new();
}

// ---------- Admin (GET api/admin/records) ----------
public class AdminRecords
{
    public int Users { get; set; }
    public int Campaigns { get; set; }
    public int CampaignVariants { get; set; }
    public int Contents { get; set; }
    public int VisualAds { get; set; }
    public int Reviews { get; set; }
    public int PromotionalMessages { get; set; }
    public int Locations { get; set; }
    public int Platforms { get; set; }
    public int Categories { get; set; }
}

// ---------- Admin users (api/admin/users) ----------
public class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
    public int CampaignCount { get; set; }
}

public class AdminCreateUserForm
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "User";
}

public class AdminEditUserForm
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? PhoneNumber { get; set; }

    [Required]
    public string Role { get; set; } = "User";
}
