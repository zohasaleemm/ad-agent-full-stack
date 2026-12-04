using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public class Category
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [JsonIgnore]
    public ICollection<Campaign> Campaigns { get; set; } = new List<Campaign>();
}
