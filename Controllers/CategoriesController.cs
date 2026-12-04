using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-15: users read (dropdowns), admins have full CRUD.
[Route("api/categories")]
public class CategoriesController : AppControllerBase
{
    public CategoriesController(ApplicationDbContext db) : base(db) { }

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name, c.Description, CampaignCount = c.Campaigns.Count })
            .ToListAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return category == null ? NotFound() : Ok(category);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(Category model)
    {
        if (await _db.Categories.AnyAsync(c => c.Name == model.Name))
            return Conflict(new { message = "A category with this name already exists." });

        var category = new Category { Name = model.Name, Description = model.Description };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = category.Id }, category);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Category model)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();
        if (await _db.Categories.AnyAsync(c => c.Name == model.Name && c.Id != id))
            return Conflict(new { message = "A category with this name already exists." });

        category.Name = model.Name;
        category.Description = model.Description;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (await _db.Campaigns.AnyAsync(c => c.CategoryId == id))
            return Conflict(new { message = "Category is used by campaigns and cannot be deleted." });

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
