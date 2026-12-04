using System.ComponentModel.DataAnnotations;

namespace AdAgent.ViewModels;

// multipart/form-data upload for a visual advertisement.
public class VisualAdViewModel
{
    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue)]
    public int CampaignId { get; set; }

    // Required on create, optional on update (keeps the old image if empty).
    public IFormFile? Image { get; set; }
}
