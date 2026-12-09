using System;

namespace ECommerce.Domain;

// Entity / aggregate root of the Customer aggregate (Address is its value object part).
public class Customer
{
    public Guid Id { get; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public Address Address { get; private set; }

    public Customer(Guid id, string firstName, string lastName, string email, Address address)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Customer id is required.", nameof(id));

        Id = id;
        FirstName = RequireText(firstName, nameof(firstName));
        LastName = RequireText(lastName, nameof(lastName));
        Email = RequireEmail(email);
        Address = address ?? throw new ArgumentNullException(nameof(address));
    }

    public string FullName() => $"{FirstName} {LastName}";

    public void Rename(string firstName, string lastName)
    {
        FirstName = RequireText(firstName, nameof(firstName));
        LastName = RequireText(lastName, nameof(lastName));
    }

    public void ChangeEmail(string email)
    {
        Email = RequireEmail(email);
    }

    public void MoveTo(Address newAddress)
    {
        Address = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
    }

    private static string RequireText(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Value is required.", paramName);
        return value.Trim();
    }

    private static string RequireEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new ArgumentException("A valid e-mail address is required.", nameof(email));
        return email.Trim().ToLowerInvariant();
    }
}
