using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Ordering;

/// <summary>Contact details captured on the order (snapshot, independent of the user account).</summary>
public class CustomerContact
{
    private CustomerContact() { } // EF Core

    public CustomerContact(string name, string phoneNumber, string? email)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Customer name is required.");
        if (!SingaporeFormats.IsValidPhoneNumber(phoneNumber))
            throw new DomainException("Phone number must be a valid Singapore number in the format +65XXXXXXXX.");

        Name = name.Trim();
        PhoneNumber = phoneNumber;
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }

    public string Name { get; private set; } = null!;
    public string PhoneNumber { get; private set; } = null!;
    public string? Email { get; private set; }
}
