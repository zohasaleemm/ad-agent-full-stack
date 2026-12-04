namespace AdAgent.ViewModels;

public class CountItem
{
    public string Label { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class DashboardViewModel
{
    public int TotalCampaigns { get; set; }
    public int ActiveCampaigns { get; set; }
    public int TotalVariants { get; set; }
    public int TotalContents { get; set; }
    public int TotalVisualAds { get; set; }
    public int TotalPromotionalMessages { get; set; }
    public int TotalReviews { get; set; }
    public double AverageRating { get; set; }
    public int? TotalUsers { get; set; }   // admin only

    public List<CountItem> CampaignsByStatus { get; set; } = new();
    public List<CountItem> CampaignsByCategory { get; set; } = new();
    public List<CountItem> ContentByPlatform { get; set; } = new();
    public List<CountItem> CampaignsByCity { get; set; } = new();
    public List<object> RecentCampaigns { get; set; } = new();
}
