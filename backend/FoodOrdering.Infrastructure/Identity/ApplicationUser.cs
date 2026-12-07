using Microsoft.AspNetCore.Identity;

namespace FoodOrdering.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
