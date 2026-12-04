using System.ComponentModel.DataAnnotations;
using AdAgent.Models;

namespace AdAgent.ViewModels;

// Form data for creating/editing a campaign. The location can be an existing LocationId,
// or a new place picked on Google Maps (LocationName + Latitude + Longitude).
public class CampaignViewModel : IValidatableObject
{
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

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    public CampaignStatus Status { get; set; } = CampaignStatus.Draft;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    public int? LocationId { get; set; }

    // New location from the map picker (optional)
    [StringLength(200)]
    public string? LocationName { get; set; }
    [StringLength(100)]
    public string? City { get; set; }
    [Range(-90, 90)]
    public double? Latitude { get; set; }
    [Range(-180, 180)]
    public double? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("End date must be on or after the start date.", new[] { nameof(EndDate) });

        if (!string.IsNullOrWhiteSpace(LocationName) && (Latitude == null || Longitude == null))
            yield return new ValidationResult("Latitude and longitude are required for a new location.", new[] { nameof(Latitude) });
    }
}
