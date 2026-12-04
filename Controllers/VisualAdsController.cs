using AdAgent.Data;
using AdAgent.Models;
using AdAgent.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-09: upload, view, update and delete visual advertisements. [Authorize] + owner check.
[Route("api/visualads")]
public class VisualAdsController : AppControllerBase
{
    private readonly IWebHostEnvironment _env;

    public VisualAdsController(ApplicationDbContext db, IWebHostEnvironment env) : base(db)
    {
        _env = env;
    }

    private IQueryable<VisualAd> AccessibleAds()
    {
        var ids = AccessibleCampaignIds();
        return _db.VisualAds.Where(a => ids.Contains(a.CampaignId));
    }

    // GET api/visualads?campaignId=1
    [HttpGet]
    public async Task<IActionResult> GetAll(int? campaignId)
    {
        var query = AccessibleAds().AsNoTracking();
        if (campaignId.HasValue) query = query.Where(a => a.CampaignId == campaignId.Value);

        return Ok(await query.OrderByDescending(a => a.UploadedAt).Select(a => new
        {
            a.Id, a.Title, a.Description, a.FilePath, a.UploadedAt, a.CampaignId,
            CampaignName = a.Campaign!.Name
        }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var ad = await AccessibleAds().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        return ad == null ? NotFound() : Ok(ad);
    }

    // POST multipart/form-data: Title, Description, CampaignId, Image
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] VisualAdViewModel model)
    {
        if (!await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });

        var error = FileStorage.Validate(model.Image);
        if (error != null) return BadRequest(new { message = error });

        var ad = new VisualAd
        {
            Title = model.Title,
            Description = model.Description,
            CampaignId = model.CampaignId,
            FilePath = await FileStorage.SaveAsync(_env, model.Image!),
            UploadedAt = DateTime.UtcNow
        };
        _db.VisualAds.Add(ad);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = ad.Id }, ad);
    }

    // PUT multipart/form-data: Image is optional (old image kept if not sent)
    [HttpPut("{id:int}")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Update(int id, [FromForm] VisualAdViewModel model)
    {
        var ad = await AccessibleAds().FirstOrDefaultAsync(a => a.Id == id);
        if (ad == null) return NotFound();

        if (model.CampaignId != ad.CampaignId && !await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });

        if (model.Image != null && model.Image.Length > 0)
        {
            var error = FileStorage.Validate(model.Image);
            if (error != null) return BadRequest(new { message = error });
            var oldPath = ad.FilePath;
            ad.FilePath = await FileStorage.SaveAsync(_env, model.Image);
            FileStorage.Delete(_env, oldPath);
        }

        ad.Title = model.Title;
        ad.Description = model.Description;
        ad.CampaignId = model.CampaignId;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var ad = await AccessibleAds().FirstOrDefaultAsync(a => a.Id == id);
        if (ad == null) return NotFound();

        FileStorage.Delete(_env, ad.FilePath);
        _db.VisualAds.Remove(ad);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
