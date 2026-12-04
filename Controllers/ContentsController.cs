using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-08: captions, headlines, hashtags, tone, language per platform. [Authorize] + owner check.
[Route("api/contents")]
public class ContentsController : AppControllerBase
{
    public ContentsController(ApplicationDbContext db) : base(db) { }

    private IQueryable<Content> AccessibleContents()
    {
        var ids = AccessibleCampaignIds();
        return _db.Contents.Where(c => ids.Contains(c.Variant!.CampaignId));
    }

    private async Task<bool> CanAccessVariantAsync(int variantId)
    {
        var ids = AccessibleCampaignIds();
        return await _db.CampaignVariants.AnyAsync(v => v.Id == variantId && ids.Contains(v.CampaignId));
    }

    // GET api/contents?variantId=1&platformId=2
    [HttpGet]
    public async Task<IActionResult> GetAll(int? variantId, int? platformId)
    {
        var query = AccessibleContents().AsNoTracking();
        if (variantId.HasValue) query = query.Where(c => c.VariantId == variantId.Value);
        if (platformId.HasValue) query = query.Where(c => c.PlatformId == platformId.Value);

        return Ok(await query.Select(c => new
        {
            c.Id, c.Headline, c.Caption, c.Description, c.Hashtags, c.Language, c.Tone,
            c.VariantId, VariantName = c.Variant!.VariantName,
            c.PlatformId, PlatformName = c.Platform!.Name
        }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var content = await AccessibleContents().AsNoTracking().Include(c => c.Platform)
            .FirstOrDefaultAsync(c => c.Id == id);
        return content == null ? NotFound() : Ok(content);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Content model)
    {
        if (!await CanAccessVariantAsync(model.VariantId))
            return BadRequest(new { message = "Variant not found." });
        if (!await _db.Platforms.AnyAsync(p => p.Id == model.PlatformId))
            return BadRequest(new { message = "Platform does not exist." });

        var content = new Content();
        Copy(model, content);
        content.VariantId = model.VariantId;
        _db.Contents.Add(content);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = content.Id }, content);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Content model)
    {
        var content = await AccessibleContents().FirstOrDefaultAsync(c => c.Id == id);
        if (content == null) return NotFound();
        if (!await _db.Platforms.AnyAsync(p => p.Id == model.PlatformId))
            return BadRequest(new { message = "Platform does not exist." });

        Copy(model, content);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var content = await AccessibleContents().FirstOrDefaultAsync(c => c.Id == id);
        if (content == null) return NotFound();

        _db.Contents.Remove(content);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void Copy(Content from, Content to)
    {
        to.Headline = from.Headline;
        to.Caption = from.Caption;
        to.Description = from.Description;
        to.Hashtags = from.Hashtags;
        to.Language = from.Language;
        to.Tone = from.Tone;
        to.PlatformId = from.PlatformId;
    }
}
