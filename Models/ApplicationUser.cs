using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace AdAgent.Models;

// Extends Identity's user (AspNetUsers) with FullName and CreatedAt.
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
}
