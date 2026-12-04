using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-10: ready-to-use messages for WhatsApp, Facebook, Instagram... [Authorize] + owner check.
[Route("api/promotionalmessages")]
public class PromotionalMessagesController : AppControllerBase
{
    public PromotionalMessagesController(ApplicationDbContext db) : base(db) { }

    private IQueryable<PromotionalMessage> AccessibleMessages()
    {
        var ids = AccessibleCampaignIds();
        return _db.PromotionalMessages.Where(m => ids.Contains(m.CampaignId));
    }

    // GET api/promotionalmessages?campaignId=1&platformId=3
    [HttpGet]
    public async Task<IActionResult> GetAll(int? campaignId, int? platformId)
    {
        var query = AccessibleMessages().AsNoTracking();
        if (campaignId.HasValue) query = query.Where(m => m.CampaignId == campaignId.Value);
        if (platformId.HasValue) query = query.Where(m => m.PlatformId == platformId.Value);

        return Ok(await query.OrderByDescending(m => m.CreatedAt).Select(m => new
        {
            m.Id, m.Title, m.MessageText, m.CreatedAt,
            m.CampaignId, CampaignName = m.Campaign!.Name,
            m.PlatformId, PlatformName = m.Platform!.Name
        }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var message = await AccessibleMessages().AsNoTracking().Include(m => m.Platform)
            .FirstOrDefaultAsync(m => m.Id == id);
        return message == null ? NotFound() : Ok(message);
    }

    [HttpPost]
    public async Task<IActionResult> Create(PromotionalMessage model)
    {
        if (!await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });
        if (!await _db.Platforms.AnyAsync(p => p.Id == model.PlatformId))
            return BadRequest(new { message = "Platform does not exist." });

        var message = new PromotionalMessage
        {
            Title = model.Title,
            MessageText = model.MessageText,
            CampaignId = model.CampaignId,
            PlatformId = model.PlatformId,
            CreatedAt = DateTime.UtcNow
        };
        _db.PromotionalMessages.Add(message);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = message.Id }, message);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, PromotionalMessage model)
    {
        var message = await AccessibleMessages().FirstOrDefaultAsync(m => m.Id == id);
        if (message == null) return NotFound();
        if (!await _db.Platforms.AnyAsync(p => p.Id == model.PlatformId))
            return BadRequest(new { message = "Platform does not exist." });
        if (model.CampaignId != message.CampaignId && !await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });

        message.Title = model.Title;
        message.MessageText = model.MessageText;
        message.PlatformId = model.PlatformId;
        message.CampaignId = model.CampaignId;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var message = await AccessibleMessages().FirstOrDefaultAsync(m => m.Id == id);
        if (message == null) return NotFound();

        _db.PromotionalMessages.Remove(message);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
