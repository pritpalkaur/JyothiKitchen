namespace FoodOrdering.Api.Common;

public static class AuthPolicies
{
    /// <summary>Requires a valid access token with the Admin role.</summary>
    public const string Admin = "Admin";
}

public static class RateLimitPolicies
{
    /// <summary>Per-IP limit on sign-in and refresh, to slow password guessing.</summary>
    public const string Auth = "auth";

    /// <summary>Per-IP limit on placing orders, against scripted spam orders.</summary>
    public const string Checkout = "checkout";
}
