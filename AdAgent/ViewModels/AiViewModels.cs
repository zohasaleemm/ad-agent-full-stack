using System.ComponentModel.DataAnnotations;

namespace AdAgent.ViewModels;

// POST api/ai/generate: what to write content for.
public class AiGenerateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a campaign.")]
    public int CampaignId { get; set; }

    public int? PlatformId { get; set; }

    [StringLength(50)]
    public string? Tone { get; set; }

    [StringLength(50)]
    public string? Language { get; set; }

    // Optional extra wishes, e.g. "mention free delivery".
    [StringLength(500)]
    public string? Instructions { get; set; }
}

// What Gemini writes. The user checks and edits it before saving it as a Content or a PromotionalMessage.
public class AiGeneratedContent
{
    public string Headline { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Hashtags { get; set; } = string.Empty;
    public string WhatsAppMessage { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
}
