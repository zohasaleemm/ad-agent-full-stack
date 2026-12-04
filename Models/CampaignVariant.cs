using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public class CampaignVariant
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string VariantName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CampaignId { get; set; }
    [JsonIgnore]
    public Campaign? Campaign { get; set; }

    public ICollection<Content> Contents { get; set; } = new List<Content>();
}
