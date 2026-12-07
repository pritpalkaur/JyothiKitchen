using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FoodOrdering.Infrastructure.Persistence.Converters;

/// <summary>SQL Server datetime2 has no kind; mark values read back as UTC so they serialise with "Z".</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
