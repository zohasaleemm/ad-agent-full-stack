using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace AdAgent.Models;

public class Platform
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [JsonIgnore]
    public ICollection<Content> Contents { get; set; } = new List<Content>();
    [JsonIgnore]
    public ICollection<PromotionalMessage> PromotionalMessages { get; set; } = new List<PromotionalMessage>();
}
