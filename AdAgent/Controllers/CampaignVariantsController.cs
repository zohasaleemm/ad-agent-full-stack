using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-07: multiple content versions per campaign. [Authorize] + owner check.
[Route("api/campaignvariants")]
public class CampaignVariantsController : AppControllerBase
{
    public CampaignVariantsController(ApplicationDbContext db) : base(db) { }

    // GET api/campaignvariants?campaignId=1
    [HttpGet]
    public async Task<IActionResult> GetAll(int? campaignId)
    {
        var ids = AccessibleCampaignIds();
        var query = _db.CampaignVariants.AsNoTracking().Where(v => ids.Contains(v.CampaignId));
        if (campaignId.HasValue) query = query.Where(v => v.CampaignId == campaignId.Value);

        return Ok(await query.OrderBy(v => v.CampaignId).ThenBy(v => v.CreatedAt)
            .Select(v => new
            {
                v.Id, v.VariantName, v.Description, v.CreatedAt, v.CampaignId,
                CampaignName = v.Campaign!.Name,
                ContentCount = v.Contents.Count
            }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var ids = AccessibleCampaignIds();
        var variant = await _db.CampaignVariants.AsNoTracking()
            .Include(v => v.Contents).ThenInclude(c => c.Platform)
            .FirstOrDefaultAsync(v => v.Id == id && ids.Contains(v.CampaignId));
        return variant == null ? NotFound() : Ok(variant);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CampaignVariant model)
    {
        if (!await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });

        var variant = new CampaignVariant
        {
            VariantName = model.VariantName,
            Description = model.Description,
            CampaignId = model.CampaignId,
            CreatedAt = DateTime.UtcNow
        };
        _db.CampaignVariants.Add(variant);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = variant.Id }, variant);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CampaignVariant model)
    {
        var ids = AccessibleCampaignIds();
        var variant = await _db.CampaignVariants.FirstOrDefaultAsync(v => v.Id == id && ids.Contains(v.CampaignId));
        if (variant == null) return NotFound();

        variant.VariantName = model.VariantName;
        variant.Description = model.Description;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ids = AccessibleCampaignIds();
        var variant = await _db.CampaignVariants.FirstOrDefaultAsync(v => v.Id == id && ids.Contains(v.CampaignId));
        if (variant == null) return NotFound();

        _db.CampaignVariants.Remove(variant); // contents cascade
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
