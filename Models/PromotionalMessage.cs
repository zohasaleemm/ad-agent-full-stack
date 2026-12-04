using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

// Ready-to-use message for WhatsApp, Facebook, Instagram, etc.
public class PromotionalMessage
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(4000)]
    public string MessageText { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CampaignId { get; set; }
    [JsonIgnore]
    public Campaign? Campaign { get; set; }

    public int PlatformId { get; set; }
    public Platform? Platform { get; set; }
}
