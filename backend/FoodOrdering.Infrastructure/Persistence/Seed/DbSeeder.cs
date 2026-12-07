using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoodOrdering.Infrastructure.Persistence.Seed;

/// <summary>Idempotent seeding: only inserts data when the relevant tables are empty.</summary>
public sealed class DbSeeder(AppDbContext db, ILogger<DbSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.Categories.AnyAsync(ct))
        {
            var catalogue = MenuSeedData.BuildCatalogue();
            db.OptionGroups.AddRange(catalogue.OptionGroups);
            db.Categories.AddRange(catalogue.Categories);
            db.Deals.AddRange(catalogue.Deals);
            await db.SaveChangesAsync(ct);
            logger.LogInformation(
                "Seeded {Categories} categories, {Items} menu items, {Groups} option groups and {Deals} deals",
                catalogue.Categories.Count, catalogue.Categories.Sum(c => c.MenuItems.Count),
                catalogue.OptionGroups.Count, catalogue.Deals.Count);
        }

        if (!await db.StoreSettings.AnyAsync(ct))
        {
            db.StoreSettings.Add(MenuSeedData.BuildStoreSettings());
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Seeded default store settings");
        }
    }
}
