using FoodOrdering.Domain.Customers;
using FoodOrdering.Domain.Store;
using FoodOrdering.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodOrdering.Infrastructure.Persistence.Configurations;

internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> b)
    {
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
    }
}

internal sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> b)
    {
        b.Property(x => x.UserId).IsRequired();
        b.Property(x => x.Label).HasMaxLength(50).IsRequired();
        b.Property(x => x.AddressLine).HasMaxLength(200).IsRequired();
        b.Property(x => x.UnitNumber).HasMaxLength(20);
        b.Property(x => x.BuildingName).HasMaxLength(100);
        b.Property(x => x.PostalCode).HasMaxLength(6).IsFixedLength().IsRequired();
        b.HasIndex(x => x.UserId);

        b.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StoreSettingsConfiguration : IEntityTypeConfiguration<StoreSettings>
{
    public void Configure(EntityTypeBuilder<StoreSettings> b)
    {
        b.Property(x => x.StoreName).HasMaxLength(100).IsRequired();
        b.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256).IsRequired();
        b.Property(x => x.AddressLine).HasMaxLength(200).IsRequired();
        b.Property(x => x.PostalCode).HasMaxLength(6).IsFixedLength().IsRequired();
        b.Property(x => x.GstRate).HasPrecision(5, 4);

        b.HasMany(x => x.OpeningHours)
            .WithOne()
            .HasForeignKey(x => x.StoreSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class OpeningHoursConfiguration : IEntityTypeConfiguration<OpeningHours>
{
    public void Configure(EntityTypeBuilder<OpeningHours> b)
    {
        b.HasIndex(x => new { x.StoreSettingsId, x.DayOfWeek }).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_OpeningHours_Range", "[IsClosed] = 1 OR [ClosesAt] > [OpensAt]"));
    }
}
