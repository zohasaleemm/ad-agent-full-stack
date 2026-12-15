using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-14: users read (dropdowns), admins have full CRUD.
[Route("api/platforms")]
public class PlatformsController : AppControllerBase
{
    public PlatformsController(ApplicationDbContext db) : base(db) { }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Platforms.AsNoTracking().OrderBy(p => p.Name).ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var platform = await _db.Platforms.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        return platform == null ? NotFound() : Ok(platform);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(Platform model)
    {
        if (await _db.Platforms.AnyAsync(p => p.Name == model.Name))
            return Conflict(new { message = "A platform with this name already exists." });

        var platform = new Platform { Name = model.Name, Description = model.Description };
        _db.Platforms.Add(platform);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = platform.Id }, platform);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Platform model)
    {
        var platform = await _db.Platforms.FindAsync(id);
        if (platform == null) return NotFound();
        if (await _db.Platforms.AnyAsync(p => p.Name == model.Name && p.Id != id))
            return Conflict(new { message = "A platform with this name already exists." });

        platform.Name = model.Name;
        platform.Description = model.Description;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var platform = await _db.Platforms.FindAsync(id);
        if (platform == null) return NotFound();

        var inUse = await _db.Contents.AnyAsync(c => c.PlatformId == id)
                 || await _db.PromotionalMessages.AnyAsync(m => m.PlatformId == id);
        if (inUse)
            return Conflict(new { message = "Platform is used by content or messages and cannot be deleted." });

        _db.Platforms.Remove(platform);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
