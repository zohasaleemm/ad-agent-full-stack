using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-11: customer reviews per campaign. [Authorize] + owner check.
[Route("api/reviews")]
public class ReviewsController : AppControllerBase
{
    public ReviewsController(ApplicationDbContext db) : base(db) { }

    private IQueryable<Review> AccessibleReviews()
    {
        var ids = AccessibleCampaignIds();
        return _db.Reviews.Where(r => ids.Contains(r.CampaignId));
    }

    // GET api/reviews?campaignId=1&minRating=4
    [HttpGet]
    public async Task<IActionResult> GetAll(int? campaignId, int? minRating)
    {
        var query = AccessibleReviews().AsNoTracking();
        if (campaignId.HasValue) query = query.Where(r => r.CampaignId == campaignId.Value);
        if (minRating.HasValue) query = query.Where(r => r.Rating >= minRating.Value);

        return Ok(await query.OrderByDescending(r => r.ReviewDate).Select(r => new
        {
            r.Id, r.ReviewerName, r.Rating, r.Comment, r.ReviewDate,
            r.CampaignId, CampaignName = r.Campaign!.Name
        }).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var review = await AccessibleReviews().AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        return review == null ? NotFound() : Ok(review);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Review model)
    {
        if (!await CanAccessCampaignAsync(model.CampaignId))
            return BadRequest(new { message = "Campaign not found." });

        var review = new Review
        {
            ReviewerName = model.ReviewerName,
            Rating = model.Rating,
            Comment = model.Comment,
            CampaignId = model.CampaignId,
            ReviewDate = DateTime.UtcNow
        };
        _db.Reviews.Add(review);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = review.Id }, review);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Review model)
    {
        var review = await AccessibleReviews().FirstOrDefaultAsync(r => r.Id == id);
        if (review == null) return NotFound();

        review.ReviewerName = model.ReviewerName;
        review.Rating = model.Rating;
        review.Comment = model.Comment;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await AccessibleReviews().FirstOrDefaultAsync(r => r.Id == id);
        if (review == null) return NotFound();

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
