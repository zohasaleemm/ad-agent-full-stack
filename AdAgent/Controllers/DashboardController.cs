using AdAgent.Data;
using AdAgent.Models;
using AdAgent.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-12: analytics dashboard. Users see their own data, admins see everything.
[Route("api/dashboard")]
public class DashboardController : AppControllerBase
{
    public DashboardController(ApplicationDbContext db) : base(db) { }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var campaigns = AccessibleCampaigns().AsNoTracking();
        var ids = AccessibleCampaignIds();

        var reviews = _db.Reviews.Where(r => ids.Contains(r.CampaignId));
        var contents = _db.Contents.Where(c => ids.Contains(c.Variant!.CampaignId));
        var messages = _db.PromotionalMessages.Where(m => ids.Contains(m.CampaignId));

        var vm = new DashboardViewModel
        {
            TotalCampaigns = await campaigns.CountAsync(),
            ActiveCampaigns = await campaigns.CountAsync(c => c.Status == CampaignStatus.Active),
            TotalVariants = await _db.CampaignVariants.CountAsync(v => ids.Contains(v.CampaignId)),
            TotalContents = await contents.CountAsync(),
            TotalVisualAds = await _db.VisualAds.CountAsync(a => ids.Contains(a.CampaignId)),
            TotalPromotionalMessages = await messages.CountAsync(),
            TotalReviews = await reviews.CountAsync(),
            AverageRating = Math.Round(await reviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0, 2),
            TotalUsers = IsAdmin ? await _db.Users.CountAsync() : null
        };

        var byStatus = await campaigns.GroupBy(c => c.Status)
            .Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        vm.CampaignsByStatus = Enum.GetValues<CampaignStatus>()
            .Select(s => new CountItem { Label = s.ToString(), Count = byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0 })
            .ToList();

        vm.CampaignsByCategory = await campaigns.GroupBy(c => c.Category!.Name)
            .Select(g => new CountItem { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync();

        // Platform distribution = contents + promotional messages per platform
        var contentPlatforms = await contents.GroupBy(c => c.Platform!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync();
        var messagePlatforms = await messages.GroupBy(m => m.Platform!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() }).ToListAsync();
        vm.ContentByPlatform = contentPlatforms.Concat(messagePlatforms)
            .GroupBy(x => x.Name)
            .Select(g => new CountItem { Label = g.Key, Count = g.Sum(x => x.Count) })
            .OrderByDescending(x => x.Count).ToList();

        vm.CampaignsByCity = await campaigns.Where(c => c.Location != null)
            .GroupBy(c => c.Location!.City ?? c.Location.Name)
            .Select(g => new CountItem { Label = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync();

        vm.RecentCampaigns = (await campaigns.OrderByDescending(c => c.CreatedAt).Take(5)
            .Select(c => new { c.Id, c.Name, c.Status, c.StartDate, c.EndDate })
            .ToListAsync()).Cast<object>().ToList();

        return Ok(vm);
    }
}
