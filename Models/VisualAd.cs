using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public class VisualAd
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    // Web path of the uploaded image, e.g. /uploads/ads/abc.png
    [Required, StringLength(300)]
    public string FilePath { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public int CampaignId { get; set; }
    [JsonIgnore]
    public Campaign? Campaign { get; set; }
}
