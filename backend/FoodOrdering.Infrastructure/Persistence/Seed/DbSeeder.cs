using FoodOrdering.Application.Auth;
using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;
using FoodOrdering.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodOrdering.Infrastructure.Persistence.Seed;

/// <summary>Idempotent seeding: only inserts data when the relevant tables are empty.</summary>
public sealed class DbSeeder(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    IOptions<AdminSeedOptions> adminSeed,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<DbSeeder> logger)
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

        await SeedAdminAsync();

        if (configuration.GetValue<bool>("Seed:SampleOrders") && !await db.Orders.AnyAsync(ct))
            await SeedSampleOrdersAsync(ct);
    }

    private async Task SeedAdminAsync()
    {
        if (!await roles.RoleExistsAsync(Roles.Admin))
            EnsureSucceeded(await roles.CreateAsync(new IdentityRole(Roles.Admin)), "create Admin role");

        var options = adminSeed.Value;
        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            if (!(await users.GetUsersInRoleAsync(Roles.Admin)).Any())
                logger.LogWarning("No admin account exists. Set AdminSeed:Email and AdminSeed:Password (user-secrets) to create one.");
            return;
        }

        var user = await users.FindByEmailAsync(options.Email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = options.Email,
                Email = options.Email,
                EmailConfirmed = true,
                FullName = options.FullName,
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            };
            EnsureSucceeded(await users.CreateAsync(user, options.Password), "create admin user");
            logger.LogInformation("Seeded admin account {Email}", options.Email);
        }

        if (!await users.IsInRoleAsync(user, Roles.Admin))
            EnsureSucceeded(await users.AddToRoleAsync(user, Roles.Admin), "add admin role");
    }

    /// <summary>Demo orders so the admin order screens have something to show before checkout exists. Development only.</summary>
    private async Task SeedSampleOrdersAsync(CancellationToken ct)
    {
        var dishes = await db.MenuItems.AsNoTracking().OrderBy(i => i.Id).Take(12).ToListAsync(ct);
        var deal = await db.Deals.AsNoTracking().OrderBy(d => d.Id).FirstOrDefaultAsync(ct);
        if (dishes.Count < 6) return;

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var samples = new (string Name, string Phone, OrderType Type, OrderStatus Status, double HoursAgo, int[] Dishes)[]
        {
            ("Priya Raman", "+6591234567", OrderType.Delivery, OrderStatus.Placed, 0.2, [0, 3, 5]),
            ("Daniel Tan", "+6581234567", OrderType.Pickup, OrderStatus.Confirmed, 0.6, [1, 2]),
            ("Aisha Rahman", "+6598765432", OrderType.Delivery, OrderStatus.Preparing, 1.1, [4, 6, 7, 8]),
            ("Wei Ling Lim", "+6590001111", OrderType.Pickup, OrderStatus.ReadyForPickup, 2.5, [9]),
            ("Rajesh Kumar", "+6587654321", OrderType.Delivery, OrderStatus.Completed, 26, [0, 10, 11]),
            ("Mei Chen", "+6593334444", OrderType.Delivery, OrderStatus.Cancelled, 30, [2, 3]),
        };

        var number = 1001;
        foreach (var s in samples)
        {
            var placedAt = now.AddHours(-s.HoursAgo);
            var items = s.Dishes.Select((index, n) =>
                OrderItem.ForMenuItem(dishes[index].Id, dishes[index].Name, dishes[index].Price, quantity: n == 0 ? 2 : 1)).ToList();
            if (deal is not null && s.Status == OrderStatus.Completed)
                items.Add(OrderItem.ForDeal(deal.Id, deal.Name, deal.Price, 1,
                    [new OrderItemOption("Choose your curry", dishes[3].Name, 0)]));

            var subtotal = items.Sum(i => i.LineTotal);
            var deliveryFee = s.Type == OrderType.Delivery && subtotal < 60 ? 5m : 0m;
            var order = Order.Place(
                $"JK-{number++}", null, new CustomerContact(s.Name, s.Phone, null), s.Type,
                s.Type == OrderType.Delivery ? new DeliveryAddress("Blk 123 Ang Mo Kio Ave 3", "#05-123", null, "560123") : null,
                items, deliveryFee, 0m, 0.09m,
                s.Type == OrderType.Delivery ? PaymentMethod.CashOnDelivery : PaymentMethod.PayAtCounter,
                placedAt, notes: "Sample order (development seed)");

            var path = s.Status switch
            {
                OrderStatus.Confirmed => [OrderStatus.Confirmed],
                OrderStatus.Preparing => [OrderStatus.Confirmed, OrderStatus.Preparing],
                OrderStatus.ReadyForPickup => [OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.ReadyForPickup],
                OrderStatus.Completed => [OrderStatus.Confirmed, OrderStatus.Preparing, OrderStatus.OutForDelivery, OrderStatus.Completed],
                OrderStatus.Cancelled => [OrderStatus.Cancelled],
                _ => Array.Empty<OrderStatus>(),
            };
            var at = placedAt;
            foreach (var next in path) order.ChangeStatus(next, at = at.AddMinutes(8));

            db.Orders.Add(order);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded {Count} sample orders", samples.Length);
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
            throw new DomainException($"Could not {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}
