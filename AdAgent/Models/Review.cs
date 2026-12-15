using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public class Review
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string ReviewerName { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(2000)]
    public string? Comment { get; set; }

    public DateTime ReviewDate { get; set; } = DateTime.UtcNow;

    public int CampaignId { get; set; }
    [JsonIgnore]
    public Campaign? Campaign { get; set; }
}
