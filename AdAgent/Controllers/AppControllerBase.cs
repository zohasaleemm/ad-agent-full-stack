using System.Security.Claims;
using AdAgent.Data;
using AdAgent.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Controllers;

// Shared helpers: current user, admin check, and the "owner check" from the role-permission matrix.
[ApiController]
[Authorize]
public abstract class AppControllerBase : ControllerBase
{
    protected readonly ApplicationDbContext _db;

    protected AppControllerBase(ApplicationDbContext db)
    {
        _db = db;
    }

    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected bool IsAdmin => User.IsInRole(Roles.Admin);

    // Users see only their own campaigns; admins see all.
    protected IQueryable<Campaign> AccessibleCampaigns()
    {
        if (IsAdmin) return _db.Campaigns;
        var userId = CurrentUserId;
        return _db.Campaigns.Where(c => c.UserId == userId);
    }

    protected Task<bool> CanAccessCampaignAsync(int campaignId) =>
        AccessibleCampaigns().AnyAsync(c => c.Id == campaignId);

    protected IQueryable<int> AccessibleCampaignIds() => AccessibleCampaigns().Select(c => c.Id);
}
