using FoodOrdering.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodOrdering.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(120).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.HasIndex(x => x.Slug).IsUnique();

        b.HasMany(x => x.MenuItems)
            .WithOne(x => x.Category)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> b)
    {
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(170).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.HasIndex(x => x.Slug).IsUnique();
        b.HasIndex(x => new { x.CategoryId, x.DisplayOrder });
        b.ToTable(t => t.HasCheckConstraint("CK_MenuItems_Price", "[Price] >= 0"));
    }
}

internal sealed class OptionGroupConfiguration : IEntityTypeConfiguration<OptionGroup>
{
    public void Configure(EntityTypeBuilder<OptionGroup> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(300);
        b.Ignore(x => x.IsRequired);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_OptionGroups_Min", "[MinSelections] >= 0");
            t.HasCheckConstraint("CK_OptionGroups_MaxGteMin", "[MaxSelections] >= [MinSelections] AND [MaxSelections] >= 1");
        });

        b.HasMany(x => x.Choices)
            .WithOne(x => x.OptionGroup)
            .HasForeignKey(x => x.OptionGroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class OptionChoiceConfiguration : IEntityTypeConfiguration<OptionChoice>
{
    public void Configure(EntityTypeBuilder<OptionChoice> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
    }
}

internal sealed class MenuItemOptionGroupConfiguration : IEntityTypeConfiguration<MenuItemOptionGroup>
{
    public void Configure(EntityTypeBuilder<MenuItemOptionGroup> b)
    {
        b.HasKey(x => new { x.MenuItemId, x.OptionGroupId });

        b.HasOne(x => x.MenuItem)
            .WithMany(x => x.OptionGroups)
            .HasForeignKey(x => x.MenuItemId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.OptionGroup)
            .WithMany(x => x.MenuItems)
            .HasForeignKey(x => x.OptionGroupId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> b)
    {
        b.Property(x => x.Name).HasMaxLength(150).IsRequired();
        b.Property(x => x.Slug).HasMaxLength(170).IsRequired();
        b.Property(x => x.Description).HasMaxLength(1000);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.HasIndex(x => x.Slug).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_Deals_Price", "[Price] >= 0"));

        b.HasMany(x => x.Slots)
            .WithOne(x => x.Deal)
            .HasForeignKey(x => x.DealId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DealSlotConfiguration : IEntityTypeConfiguration<DealSlot>
{
    public void Configure(EntityTypeBuilder<DealSlot> b)
    {
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.ToTable(t => t.HasCheckConstraint("CK_DealSlots_Quantity", "[Quantity] >= 1"));

        b.HasMany(x => x.EligibleItems)
            .WithMany(x => x.DealSlots)
            .UsingEntity(j => j.ToTable("DealSlotItems"));
    }
}
