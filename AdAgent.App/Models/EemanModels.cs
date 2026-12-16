using System.ComponentModel.DataAnnotations;

namespace AdAgent.App.Models;

// ---------- Google Maps (GET api/locations/maps-config) ----------
public class MapsConfig
{
    public string? ApiKey { get; set; }

    // False when no real key is set, so screens show the manual fallback instead of a map.
    public bool HasKey => !string.IsNullOrWhiteSpace(ApiKey) &&
                          !ApiKey.StartsWith("PUT-YOUR", StringComparison.OrdinalIgnoreCase);
}

// Sent to adMaps.showMarkers (camelCase JSON: name, city, latitude, longitude).
public class MapMarker
{
    public string Name { get; set; } = string.Empty;
    public string? City { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

// ---------- Campaigns ----------
public static class CampaignStatuses
{
    public static readonly string[] All = { "Draft", "Active", "Paused", "Completed" };

    public static string BadgeClass(string? status) => status switch
    {
        "Active" => "bg-success",
        "Paused" => "bg-warning text-dark",
        "Completed" => "bg-secondary",
        _ => "bg-info text-dark" // Draft
    };
}

// One row of GET api/campaigns
public class CampaignListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? TargetAudience { get; set; }
    public string? Goal { get; set; }
    public decimal Price { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime CreatedAt { get; set; }
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public int? LocationId { get; set; }
    public string? LocationName { get; set; }
    public string? City { get; set; }
    public string? Owner { get; set; }
    public int VariantCount { get; set; }
    public int VisualAdCount { get; set; }
    public int ReviewCount { get; set; }
}

// GET api/campaigns/{id} - the full campaign with its children
public class CampaignDetailsDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? TargetAudience { get; set; }
    public string? Goal { get; set; }
    public decimal Price { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Status { get; set; } = "Draft";
    public DateTime CreatedAt { get; set; }
    public int CategoryId { get; set; }
    public LookupItem? Category { get; set; }
    public int? LocationId { get; set; }
    public LocationDto? Location { get; set; }
    public List<CampaignDetailVariant> Variants { get; set; } = new();
    public List<CampaignDetailVisualAd> VisualAds { get; set; } = new();
    public List<CampaignDetailReview> Reviews { get; set; } = new();
    public List<CampaignDetailMessage> PromotionalMessages { get; set; } = new();
}

public class CampaignDetailVariant
{
    public int Id { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<CampaignDetailContent> Contents { get; set; } = new();
}

public class CampaignDetailContent
{
    public int Id { get; set; }
    public string Headline { get; set; } = string.Empty;
    public string? Caption { get; set; }
    public string? Hashtags { get; set; }
    public string? Language { get; set; }
    public string? Tone { get; set; }
    public LookupItem? Platform { get; set; }
}

public class CampaignDetailVisualAd
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}

public class CampaignDetailReview
{
    public int Id { get; set; }
    public string ReviewerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime ReviewDate { get; set; }
}

public class CampaignDetailMessage
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public LookupItem? Platform { get; set; }
}

// Location choice on the campaign form.
public enum CampaignLocationMode
{
    None,
    Existing,
    New
}

// Create/edit form. Matches AdAgent/ViewModels/CampaignViewModel.cs.
public class CampaignFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Campaign name is required.")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Product name is required.")]
    [StringLength(150)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(300)]
    public string? TargetAudience { get; set; }

    [StringLength(500)]
    public string? Goal { get; set; }

    [Range(0, 100000000, ErrorMessage = "Price must be between 0 and 100,000,000.")]
    public decimal Price { get; set; }

    [Required]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(30);

    [Required]
    public string Status { get; set; } = "Draft";

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }

    public CampaignLocationMode LocationMode { get; set; } = CampaignLocationMode.None;

    public int? LocationId { get; set; }

    [StringLength(200)]
    public string? LocationName { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    public double? Latitude { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    public double? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
            yield return new ValidationResult("End date must be on or after the start date.", new[] { nameof(EndDate) });

        if (LocationMode == CampaignLocationMode.Existing && LocationId is null or 0)
            yield return new ValidationResult("Please select a location.", new[] { nameof(LocationId) });

        if (LocationMode == CampaignLocationMode.New)
        {
            if (string.IsNullOrWhiteSpace(LocationName))
                yield return new ValidationResult("Pick a place on the map or enter a location name.", new[] { nameof(LocationName) });
            if (Latitude == null || Longitude == null)
                yield return new ValidationResult("Latitude and longitude are required for a new location.", new[] { nameof(Latitude) });
        }
    }

    // JSON body for POST/PUT api/campaigns (fields of CampaignViewModel).
    public object ToRequest() => new
    {
        name = Name.Trim(),
        productName = ProductName.Trim(),
        targetAudience = Clean(TargetAudience),
        goal = Clean(Goal),
        price = Price,
        startDate = StartDate.Date,
        endDate = EndDate.Date,
        status = Status,
        categoryId = CategoryId,
        locationId = LocationMode == CampaignLocationMode.Existing ? LocationId : null,
        locationName = LocationMode == CampaignLocationMode.New ? Clean(LocationName) : null,
        city = LocationMode == CampaignLocationMode.New ? Clean(City) : null,
        latitude = LocationMode == CampaignLocationMode.New ? Latitude : null,
        longitude = LocationMode == CampaignLocationMode.New ? Longitude : null
    };

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}

// ---------- Locations ----------
// GET api/locations (campaignCount only in the list) and GET api/locations/{id}
public class LocationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? City { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int CampaignCount { get; set; }

    public string Label => string.IsNullOrWhiteSpace(City) ? Name : $"{Name} ({City})";
}

public class LocationForm
{
    [Required(ErrorMessage = "Location name is required.")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? City { get; set; }

    [Required(ErrorMessage = "Latitude is required.")]
    [Range(-90, 90, ErrorMessage = "Latitude must be between -90 and 90.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Longitude is required.")]
    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180.")]
    public double? Longitude { get; set; }

    public object ToRequest() => new
    {
        name = Name.Trim(),
        city = string.IsNullOrWhiteSpace(City) ? null : City.Trim(),
        latitude = Latitude ?? 0,
        longitude = Longitude ?? 0
    };
}

// ---------- AI content (api/ai) ----------
public class AiStatus
{
    public bool Enabled { get; set; }
}

public static class AiOptions
{
    // Same tones as the Contents screen.
    public static readonly string[] Tones = { "Friendly", "Professional", "Warm", "Exciting", "Formal" };
    public static readonly string[] Languages = { "English", "Urdu", "Roman Urdu" };
}

public class AiGenerateForm
{
    public int PlatformId { get; set; }
    public string Tone { get; set; } = "Friendly";
    public string Language { get; set; } = "English";

    [StringLength(500)]
    public string? Instructions { get; set; }
}

// Returned by POST api/ai/generate; the user can edit every field before saving.
public class AiContentResult
{
    public string Headline { get; set; } = string.Empty;
    public string Caption { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Hashtags { get; set; } = string.Empty;
    public string WhatsAppMessage { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
}
