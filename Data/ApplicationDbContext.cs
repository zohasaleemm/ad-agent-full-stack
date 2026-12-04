using AdAgent.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AdAgent.Data;

// Identity tables + application tables in one SQL Server database.
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignVariant> CampaignVariants => Set<CampaignVariant>();
    public DbSet<Content> Contents => Set<Content>();
    public DbSet<VisualAd> VisualAds => Set<VisualAd>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<PromotionalMessage> PromotionalMessages => Set<PromotionalMessage>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // User 1 : 0..* Campaign (deleting a user removes their campaigns)
        builder.Entity<Campaign>()
            .HasOne(c => c.User).WithMany(u => u.Campaigns)
            .HasForeignKey(c => c.UserId).IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Category 1 : 0..* Campaign (category in use cannot be deleted)
        builder.Entity<Campaign>()
            .HasOne(c => c.Category).WithMany(c => c.Campaigns)
            .HasForeignKey(c => c.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Location 0..1 : 0..* Campaign (deleting a location clears it from campaigns)
        builder.Entity<Campaign>()
            .HasOne(c => c.Location).WithMany(l => l.Campaigns)
            .HasForeignKey(c => c.LocationId).IsRequired(false)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Campaign>().Property(c => c.Price).HasPrecision(18, 2);
        builder.Entity<Campaign>().Property(c => c.Status).HasConversion<string>().HasMaxLength(20);

        // Campaign composition: variants, visual ads, reviews, messages are cascade deleted
        builder.Entity<CampaignVariant>()
            .HasOne(v => v.Campaign).WithMany(c => c.Variants)
            .HasForeignKey(v => v.CampaignId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VisualAd>()
            .HasOne(a => a.Campaign).WithMany(c => c.VisualAds)
            .HasForeignKey(a => a.CampaignId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Review>()
            .HasOne(r => r.Campaign).WithMany(c => c.Reviews)
            .HasForeignKey(r => r.CampaignId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PromotionalMessage>()
            .HasOne(m => m.Campaign).WithMany(c => c.PromotionalMessages)
            .HasForeignKey(m => m.CampaignId).OnDelete(DeleteBehavior.Cascade);

        // CampaignVariant 1 : 0..* Content (cascade)
        builder.Entity<Content>()
            .HasOne(c => c.Variant).WithMany(v => v.Contents)
            .HasForeignKey(c => c.VariantId).OnDelete(DeleteBehavior.Cascade);

        // Platform lookups: delete restricted while in use
        builder.Entity<Content>()
            .HasOne(c => c.Platform).WithMany(p => p.Contents)
            .HasForeignKey(c => c.PlatformId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PromotionalMessage>()
            .HasOne(m => m.Platform).WithMany(p => p.PromotionalMessages)
            .HasForeignKey(m => m.PlatformId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Platform>().HasIndex(p => p.Name).IsUnique();
        builder.Entity<Category>().HasIndex(c => c.Name).IsUnique();
    }
}
