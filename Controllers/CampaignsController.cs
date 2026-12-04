using AdAgent.Data;
using AdAgent.Models;
using AdAgent.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-05 / UC-06: campaign CRUD with Google Maps target location. [Authorize] + owner check.
[Route("api/campaigns")]
public class CampaignsController : AppControllerBase
{
    private readonly IWebHostEnvironment _env;

    public CampaignsController(ApplicationDbContext db, IWebHostEnvironment env) : base(db)
    {
        _env = env;
    }

    // GET api/campaigns?search=shawl&status=Active&categoryId=1
    [HttpGet]
    public async Task<IActionResult> GetAll(string? search, CampaignStatus? status, int? categoryId)
    {
        var query = AccessibleCampaigns().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.Name.Contains(search) || c.ProductName.Contains(search));
        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);
        if (categoryId.HasValue)
            query = query.Where(c => c.CategoryId == categoryId.Value);

        var list = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id, c.Name, c.ProductName, c.TargetAudience, c.Goal, c.Price,
                c.StartDate, c.EndDate, c.Status, c.CreatedAt,
                c.CategoryId, CategoryName = c.Category!.Name,
                c.LocationId, LocationName = c.Location != null ? c.Location.Name : null,
                City = c.Location != null ? c.Location.City : null,
                Owner = c.User!.Email,
                VariantCount = c.Variants.Count,
                VisualAdCount = c.VisualAds.Count,
                ReviewCount = c.Reviews.Count
            })
            .ToListAsync();

        return Ok(list);
    }

    // GET api/campaigns/5  -> campaign details page data
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var campaign = await AccessibleCampaigns().AsNoTracking()
            .Include(c => c.Category)
            .Include(c => c.Location)
            .Include(c => c.Variants).ThenInclude(v => v.Contents).ThenInclude(ct => ct.Platform)
            .Include(c => c.VisualAds)
            .Include(c => c.Reviews)
            .Include(c => c.PromotionalMessages).ThenInclude(m => m.Platform)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (campaign == null) return NotFound();
        return Ok(campaign);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CampaignViewModel model)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId))
            return BadRequest(new { message = "Category does not exist." });

        var campaign = new Campaign { UserId = CurrentUserId, CreatedAt = DateTime.UtcNow };
        var error = await ApplyAsync(campaign, model);
        if (error != null) return BadRequest(new { message = error });

        _db.Campaigns.Add(campaign);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = campaign.Id }, new { campaign.Id, campaign.Name });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CampaignViewModel model)
    {
        var campaign = await AccessibleCampaigns().FirstOrDefaultAsync(c => c.Id == id);
        if (campaign == null) return NotFound();

        if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId))
            return BadRequest(new { message = "Category does not exist." });

        var error = await ApplyAsync(campaign, model);
        if (error != null) return BadRequest(new { message = error });

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var campaign = await AccessibleCampaigns().Include(c => c.VisualAds).FirstOrDefaultAsync(c => c.Id == id);
        if (campaign == null) return NotFound();

        // Child rows are cascade deleted by the database; image files are removed here.
        foreach (var ad in campaign.VisualAds)
            FileStorage.Delete(_env, ad.FilePath);

        _db.Campaigns.Remove(campaign);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Copies form values onto the entity; creates a Location if one was picked on the map.
    private async Task<string?> ApplyAsync(Campaign c, CampaignViewModel m)
    {
        c.Name = m.Name;
        c.ProductName = m.ProductName;
        c.TargetAudience = m.TargetAudience;
        c.Goal = m.Goal;
        c.Price = m.Price;
        c.StartDate = m.StartDate;
        c.EndDate = m.EndDate;
        c.Status = m.Status;
        c.CategoryId = m.CategoryId;

        if (!string.IsNullOrWhiteSpace(m.LocationName) && m.Latitude.HasValue && m.Longitude.HasValue)
        {
            c.Location = new Location
            {
                Name = m.LocationName,
                City = m.City,
                Latitude = m.Latitude.Value,
                Longitude = m.Longitude.Value
            };
        }
        else if (m.LocationId.HasValue)
        {
            if (!await _db.Locations.AnyAsync(l => l.Id == m.LocationId.Value))
                return "Location does not exist.";
            c.LocationId = m.LocationId;
        }
        else
        {
            c.LocationId = null;
        }
        return null;
    }
}
