using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Ordering;
using FoodOrdering.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodOrdering.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.OrderNumber).IsUnique();
        b.HasIndex(x => x.PublicId).IsUnique();
        b.HasIndex(x => new { x.CustomerId, x.PlacedAtUtc });
        b.HasIndex(x => new { x.Status, x.PlacedAtUtc });

        b.Property(x => x.Notes).HasMaxLength(500);
        b.Property(x => x.GstRate).HasPrecision(5, 4);
        b.Property(x => x.RowVersion).IsRowVersion();

        b.OwnsOne(x => x.Contact, c =>
        {
            c.Property(p => p.Name).HasColumnName("CustomerName").HasMaxLength(100).IsRequired();
            c.Property(p => p.PhoneNumber).HasColumnName("CustomerPhone").HasMaxLength(20).IsRequired();
            c.Property(p => p.Email).HasColumnName("CustomerEmail").HasMaxLength(256);
        });
        b.Navigation(x => x.Contact).IsRequired();

        b.OwnsOne(x => x.DeliveryAddress, a =>
        {
            a.Property(p => p.AddressLine).HasColumnName("DeliveryAddressLine").HasMaxLength(200);
            a.Property(p => p.UnitNumber).HasColumnName("DeliveryUnitNumber").HasMaxLength(20);
            a.Property(p => p.BuildingName).HasColumnName("DeliveryBuildingName").HasMaxLength(100);
            a.Property(p => p.PostalCode).HasColumnName("DeliveryPostalCode").HasMaxLength(6);
        });

        b.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasMany(x => x.StatusHistory)
            .WithOne()
            .HasForeignKey(x => x.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Ignore(x => x.CanBeCancelledByCustomer);
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(300);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_OrderItems_Quantity", $"[Quantity] BETWEEN 1 AND {OrderItem.MaxQuantity}");
            t.HasCheckConstraint("CK_OrderItems_Source",
                "([MenuItemId] IS NULL OR [DealId] IS NULL)");
        });

        // Keep order history if a menu item or deal is later deleted.
        b.HasOne<MenuItem>().WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne<Deal>().WithMany().HasForeignKey(x => x.DealId).OnDelete(DeleteBehavior.SetNull);

        b.HasMany(x => x.Options)
            .WithOne()
            .HasForeignKey(x => x.OrderItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class OrderItemOptionConfiguration : IEntityTypeConfiguration<OrderItemOption>
{
    public void Configure(EntityTypeBuilder<OrderItemOption> b)
    {
        b.ToTable("OrderItemOptions");
        b.Property(x => x.GroupName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ChoiceName).HasMaxLength(150).IsRequired();
    }
}

internal sealed class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> b)
    {
        b.Property(x => x.Note).HasMaxLength(300);
        b.HasIndex(x => new { x.OrderId, x.ChangedAtUtc });
    }
}
