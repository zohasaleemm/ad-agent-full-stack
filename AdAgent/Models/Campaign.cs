using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public enum CampaignStatus
{
    Draft,
    Active,
    Paused,
    Completed
}

public class Campaign
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(300)]
    public string? TargetAudience { get; set; }

    [StringLength(500)]
    public string? Goal { get; set; }

    [Range(0, 100000000)]
    public decimal Price { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int? LocationId { get; set; }
    public Location? Location { get; set; }

    // Owner of the campaign (FK to AspNetUsers). Never serialized.
    public string UserId { get; set; } = string.Empty;
    [JsonIgnore]
    public ApplicationUser? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CampaignVariant> Variants { get; set; } = new List<CampaignVariant>();
    public ICollection<VisualAd> VisualAds { get; set; } = new List<VisualAd>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<PromotionalMessage> PromotionalMessages { get; set; } = new List<PromotionalMessage>();
}
