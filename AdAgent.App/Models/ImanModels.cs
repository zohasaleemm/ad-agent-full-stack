using System.ComponentModel.DataAnnotations;

namespace AdAgent.App.Models;

// ---------- Categories ----------
public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CampaignCount { get; set; }
}

public class CategoryForm
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(80, ErrorMessage = "Name can be at most 80 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Description can be at most 300 characters.")]
    public string? Description { get; set; }
}

// ---------- Platforms ----------
public class PlatformDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class PlatformForm
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(50, ErrorMessage = "Name can be at most 50 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Description can be at most 300 characters.")]
    public string? Description { get; set; }
}

// ---------- Reviews ----------
public class ReviewDto
{
    public int Id { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime ReviewDate { get; set; }
    public int CampaignId { get; set; }
    public string? CampaignName { get; set; }
}

public class ReviewForm
{
    [Required(ErrorMessage = "Reviewer name is required.")]
    [StringLength(100, ErrorMessage = "Reviewer name can be at most 100 characters.")]
    public string ReviewerName { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5.")]
    public int Rating { get; set; } = 5;

    [StringLength(2000, ErrorMessage = "Comment can be at most 2000 characters.")]
    public string? Comment { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a campaign.")]
    public int CampaignId { get; set; }
}

// ---------- Profile ----------
public class ProfileDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class ProfileForm
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, ErrorMessage = "Full name can be at most 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Enter a valid phone number.")]
    public string? PhoneNumber { get; set; }
}

public class ChangePasswordForm
{
    [Required(ErrorMessage = "Current password is required.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [MinLength(6, ErrorMessage = "New password must be at least 6 characters.")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm the new password.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
