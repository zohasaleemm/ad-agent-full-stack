using System.ComponentModel.DataAnnotations;

namespace AdAgent.App.Models;

// ---------- Campaign variants ----------
public class VariantDto
{
    public int Id { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public int CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public int ContentCount { get; set; }
}

public class VariantForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Variant name is required.")]
    [StringLength(100)]
    public string VariantName { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a campaign.")]
    public int CampaignId { get; set; }
}

// ---------- Marketing contents ----------
public class ContentDto
{
    public int Id { get; set; }
    public string Headline { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public string? Description { get; set; }
    public string? Hashtags { get; set; }
    public string Language { get; set; } = "English";
    public string? Tone { get; set; }
    public int VariantId { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public int PlatformId { get; set; }
    public string PlatformName { get; set; } = string.Empty;
}

public class ContentForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Headline is required.")]
    [StringLength(200)]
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

    [Range(1, int.MaxValue, ErrorMessage = "Select a variant.")]
    public int VariantId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a platform.")]
    public int PlatformId { get; set; }
}

// ---------- Visual ads ----------
public class VisualAdDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public int CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
}

public class VisualAdForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a campaign.")]
    public int CampaignId { get; set; }
}

// ---------- Promotional messages ----------
public class MessageDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public int PlatformId { get; set; }
    public string PlatformName { get; set; } = string.Empty;
}

public class MessageForm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Title is required.")]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Message text is required.")]
    [StringLength(4000)]
    public string MessageText { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Select a campaign.")]
    public int CampaignId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a platform.")]
    public int PlatformId { get; set; }
}
