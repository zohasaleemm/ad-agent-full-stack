using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-06 / FR-17..19: target locations picked on Google Maps. Any logged-in user.
[Route("api/locations")]
public class LocationsController : AppControllerBase
{
    private readonly IConfiguration _config;

    public LocationsController(ApplicationDbContext db, IConfiguration config) : base(db)
    {
        _config = config;
    }

    // The frontend loads the Google Maps JS API with this key.
    [HttpGet("maps-config")]
    public IActionResult MapsConfig() => Ok(new { apiKey = _config["GoogleMaps:ApiKey"] });

    [HttpGet]
    public async Task<IActionResult> GetAll(string? city)
    {
        var query = _db.Locations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(city)) query = query.Where(l => l.City == city);
        return Ok(await query.OrderBy(l => l.City).ThenBy(l => l.Name)
            .Select(l => new { l.Id, l.Name, l.City, l.Latitude, l.Longitude, CampaignCount = l.Campaigns.Count })
            .ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var location = await _db.Locations.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        return location == null ? NotFound() : Ok(location);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Location model)
    {
        var location = new Location { Name = model.Name, City = model.City, Latitude = model.Latitude, Longitude = model.Longitude };
        _db.Locations.Add(location);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = location.Id }, location);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Location model)
    {
        var location = await _db.Locations.FindAsync(id);
        if (location == null) return NotFound();

        location.Name = model.Name;
        location.City = model.City;
        location.Latitude = model.Latitude;
        location.Longitude = model.Longitude;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var location = await _db.Locations.FindAsync(id);
        if (location == null) return NotFound();

        // Only admins may delete a location that other users' campaigns use.
        var userId = CurrentUserId;
        var usedByOthers = await _db.Campaigns.AnyAsync(c => c.LocationId == id && c.UserId != userId);
        if (usedByOthers && !IsAdmin)
            return Conflict(new { message = "This location is used by other campaigns." });

        _db.Locations.Remove(location); // campaigns' LocationId set to NULL
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
