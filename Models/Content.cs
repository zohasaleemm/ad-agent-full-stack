using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

// Marketing content (headline, caption, hashtags...) written for one platform inside a variant.
public class Content
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Headline { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Caption { get; set; }

    [StringLength(4000)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Hashtags { get; set; }

    [StringLength(50)]
    public string Language { get; set; } = "English";

    [StringLength(50)]
    public string? Tone { get; set; }

    public int VariantId { get; set; }
    [JsonIgnore]
    public CampaignVariant? Variant { get; set; }

    public int PlatformId { get; set; }
    public Platform? Platform { get; set; }
}
