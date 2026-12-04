using AdAgent.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Data;

// Creates/updates the database and inserts roles, an admin, lookup data and one demo campaign.
public static class DbSeeder
{
    public const string AdminEmail = "admin@adagent.com";
    public const string AdminPassword = "Admin@123";
    public const string DemoEmail = "user@adagent.com";
    public const string DemoPassword = "User@123";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Use migrations if the team has added them, otherwise create the schema directly.
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var admin = await EnsureUserAsync(userManager, AdminEmail, AdminPassword, "System Administrator", Roles.Admin);
        var demo = await EnsureUserAsync(userManager, DemoEmail, DemoPassword, "Demo User", Roles.User);

        if (!await db.Platforms.AnyAsync())
        {
            db.Platforms.AddRange(
                new Platform { Name = "Facebook", Description = "Facebook posts and ads" },
                new Platform { Name = "Instagram", Description = "Instagram posts, stories and reels" },
                new Platform { Name = "WhatsApp", Description = "WhatsApp broadcast messages" },
                new Platform { Name = "TikTok", Description = "Short video captions" },
                new Platform { Name = "LinkedIn", Description = "Professional posts" });
        }

        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Fashion", Description = "Clothing, shoes and accessories" },
                new Category { Name = "Food & Beverage", Description = "Restaurants, cafes, bakeries" },
                new Category { Name = "Electronics", Description = "Phones, laptops, gadgets" },
                new Category { Name = "Beauty", Description = "Cosmetics and skincare" },
                new Category { Name = "Services", Description = "Education, salons, repairs, etc." });
        }

        if (!await db.Locations.AnyAsync())
        {
            db.Locations.AddRange(
                new Location { Name = "Blue Area", City = "Islamabad", Latitude = 33.7104, Longitude = 73.0551 },
                new Location { Name = "Gulberg", City = "Lahore", Latitude = 31.5204, Longitude = 74.3587 },
                new Location { Name = "Clifton", City = "Karachi", Latitude = 24.8138, Longitude = 67.0300 });
        }

        await db.SaveChangesAsync();

        // One demo campaign so the dashboard is not empty on first run.
        if (demo != null && !await db.Campaigns.AnyAsync())
        {
            var facebook = await db.Platforms.FirstAsync(p => p.Name == "Facebook");
            var whatsapp = await db.Platforms.FirstAsync(p => p.Name == "WhatsApp");
            var campaign = new Campaign
            {
                Name = "Winter Sale 2026",
                ProductName = "Woollen Shawls",
                TargetAudience = "Women 20-45 in Islamabad",
                Goal = "Increase online orders by 30% in December",
                Price = 3500,
                StartDate = new DateTime(2026, 12, 1),
                EndDate = new DateTime(2026, 12, 31),
                Status = CampaignStatus.Active,
                CategoryId = (await db.Categories.FirstAsync(c => c.Name == "Fashion")).Id,
                LocationId = (await db.Locations.FirstAsync(l => l.City == "Islamabad")).Id,
                UserId = demo.Id
            };
            var variant = new CampaignVariant { VariantName = "Variant A - Emotional", Description = "Warmth and family angle" };
            variant.Contents.Add(new Content
            {
                Headline = "Wrap yourself in warmth",
                Caption = "Hand-woven shawls, now 25% off for winter.",
                Hashtags = "#WinterSale #Shawls #Islamabad",
                Language = "English",
                Tone = "Warm",
                PlatformId = facebook.Id
            });
            campaign.Variants.Add(variant);
            campaign.PromotionalMessages.Add(new PromotionalMessage
            {
                Title = "WhatsApp broadcast",
                MessageText = "Winter Sale is live! 25% off all woollen shawls till 31 Dec. Reply ORDER to buy.",
                PlatformId = whatsapp.Id
            });
            campaign.Reviews.Add(new Review { ReviewerName = "Ayesha", Rating = 5, Comment = "Lovely quality, fast delivery." });
            db.Campaigns.Add(campaign);
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(UserManager<ApplicationUser> userManager,
        string email, string password, string fullName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded) return null;
        }
        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
        return user;
    }
}
