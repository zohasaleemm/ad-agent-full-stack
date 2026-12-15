using AdAgent.Data;
using AdAgent.Models;
using AdAgent.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// UC-13 / UC-16: admin manages users and all application records.
[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager, IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    // GET api/admin/users?search=ali
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(string? search)
    {
        var query = _userManager.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.FullName.Contains(search) || u.Email!.Contains(search));

        var users = await query.OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.Email, u.PhoneNumber, u.CreatedAt, CampaignCount = u.Campaigns.Count })
            .ToListAsync();

        // Role names in one query instead of one per user.
        var roles = await (from ur in _db.UserRoles
                           join r in _db.Roles on ur.RoleId equals r.Id
                           select new { ur.UserId, r.Name }).ToListAsync();

        return Ok(users.Select(u => new UserInfoViewModel
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            PhoneNumber = u.PhoneNumber,
            CreatedAt = u.CreatedAt,
            CampaignCount = u.CampaignCount,
            Roles = roles.Where(r => r.UserId == u.Id).Select(r => r.Name!).ToList()
        }));
    }

    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();
        return Ok(new UserInfoViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            CreatedAt = user.CreatedAt,
            Roles = await _userManager.GetRolesAsync(user),
            CampaignCount = await _db.Campaigns.CountAsync(c => c.UserId == id)
        });
    }

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(AdminCreateUserViewModel model)
    {
        if (await _userManager.FindByEmailAsync(model.Email) != null)
            return Conflict(new { message = "An account with this email already exists." });

        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName, EmailConfirmed = true };
        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        await _userManager.AddToRoleAsync(user, model.Role);
        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, new { user.Id, user.Email, model.Role });
    }

    [HttpPut("users/{id}")]
    public async Task<IActionResult> UpdateUser(string id, AdminEditUserViewModel model)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing != null && existing.Id != id)
            return Conflict(new { message = "Another account already uses this email." });

        if (id == _userManager.GetUserId(User) && model.Role != Roles.Admin)
            return BadRequest(new { message = "You cannot remove your own admin role." });

        user.FullName = model.FullName;
        user.Email = model.Email;
        user.UserName = model.Email;
        user.PhoneNumber = model.PhoneNumber;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (!currentRoles.Contains(model.Role) || currentRoles.Count != 1)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, model.Role);
        }
        return NoContent();
    }

    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(string id)
    {
        if (id == _userManager.GetUserId(User))
            return BadRequest(new { message = "You cannot delete your own account." });

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Remove the user's uploaded images; campaigns and child rows cascade in the database.
        var files = await _db.VisualAds.Where(a => a.Campaign!.UserId == id).Select(a => a.FilePath).ToListAsync();
        foreach (var f in files) FileStorage.Delete(_env, f);

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        return NoContent();
    }

    // GET api/admin/records -> counts of every table for the admin dashboard
    [HttpGet("records")]
    public async Task<IActionResult> Records() => Ok(new
    {
        Users = await _db.Users.CountAsync(),
        Campaigns = await _db.Campaigns.CountAsync(),
        CampaignVariants = await _db.CampaignVariants.CountAsync(),
        Contents = await _db.Contents.CountAsync(),
        VisualAds = await _db.VisualAds.CountAsync(),
        Reviews = await _db.Reviews.CountAsync(),
        PromotionalMessages = await _db.PromotionalMessages.CountAsync(),
        Locations = await _db.Locations.CountAsync(),
        Platforms = await _db.Platforms.CountAsync(),
        Categories = await _db.Categories.CountAsync()
    });
}
