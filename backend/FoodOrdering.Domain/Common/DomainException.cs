namespace FoodOrdering.Domain.Common;

/// <summary>Thrown when a business rule (invariant) would be violated.</summary>
public class DomainException(string message) : Exception(message);
