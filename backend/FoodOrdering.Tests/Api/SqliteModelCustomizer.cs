using FoodOrdering.Domain.Ordering;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FoodOrdering.Tests.Api;

/// <summary>
/// SQLite has no rowversion type, so the database never fills Orders.RowVersion. In tests the
/// app supplies the (empty) value instead; concurrency behaviour is covered against SQL Server only.
/// </summary>
internal sealed class SqliteModelCustomizer(ModelCustomizerDependencies dependencies) : RelationalModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);
        modelBuilder.Entity<Order>().Property(o => o.RowVersion).ValueGeneratedNever();
    }
}
