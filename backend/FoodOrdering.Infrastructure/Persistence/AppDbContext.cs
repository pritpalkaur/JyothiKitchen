using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Customers;
using FoodOrdering.Domain.Ordering;
using FoodOrdering.Domain.Store;
using FoodOrdering.Infrastructure.Identity;
using FoodOrdering.Infrastructure.Persistence.Converters;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<OptionGroup> OptionGroups => Set<OptionGroup>();
    public DbSet<OptionChoice> OptionChoices => Set<OptionChoice>();
    public DbSet<MenuItemOptionGroup> MenuItemOptionGroups => Set<MenuItemOptionGroup>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<DealSlot> DealSlots => Set<DealSlot>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tables
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money: SGD with cents.
        configurationBuilder.Properties<decimal>().HavePrecision(10, 2);

        // Persist all timestamps as UTC.
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

        // Store enums as readable strings.
        var enumTypes = typeof(Domain.AssemblyReference).Assembly.GetTypes()
            .Where(t => t.IsEnum)
            .Append(typeof(DayOfWeek));
        foreach (var enumType in enumTypes)
        {
            configurationBuilder.Properties(enumType).HaveConversion<string>().HaveMaxLength(32);
        }
    }
}
