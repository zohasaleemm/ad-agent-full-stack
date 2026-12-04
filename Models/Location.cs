using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

// Target location picked on Google Maps.
public class Location
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? City { get; set; }

    [Range(-90, 90)]
    public double Latitude { get; set; }

    [Range(-180, 180)]
    public double Longitude { get; set; }

    [JsonIgnore]
    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
}
