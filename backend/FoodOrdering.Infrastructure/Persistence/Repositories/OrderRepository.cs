using FoodOrdering.Application.Admin.Orders;
using FoodOrdering.Application.Ordering;
using FoodOrdering.Domain.Ordering;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository(AppDbContext db) : IOrderRepository, ICheckoutOrderRepository
{
    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedAsync(OrderFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.Orders.AsNoTracking();

        if (filter.Status is { } status) query = query.Where(o => o.Status == status);
        if (filter.OrderType is { } type) query = query.Where(o => o.OrderType == type);
        if (filter.FromUtc is { } from) query = query.Where(o => o.PlacedAtUtc >= from);
        if (filter.ToUtcExclusive is { } to) query = query.Where(o => o.PlacedAtUtc < to);

        if (filter.Search is { } search)
        {
            var term = search.ToLower();
            var digits = new string(search.Where(char.IsDigit).ToArray());
            query = query.Where(o =>
                o.OrderNumber.ToLower().Contains(term)
                || o.Contact.Name.ToLower().Contains(term)
                || (digits.Length >= 4 && o.Contact.PhoneNumber.Contains(digits)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(o => o.Items)
            .OrderByDescending(o => o.PlacedAtUtc).ThenByDescending(o => o.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public Task<bool> OrderNumberExistsAsync(string orderNumber, CancellationToken cancellationToken = default) =>
        db.Orders.AnyAsync(o => o.OrderNumber == orderNumber, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);

    public Task<Order?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default) =>
        db.Orders
            .AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Options)
            .Include(o => o.StatusHistory)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.PublicId == publicId, cancellationToken);
}
