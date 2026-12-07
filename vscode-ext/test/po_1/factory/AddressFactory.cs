using Residency.Domain.ValueObjects;

namespace Residency.Domain.Factories;

public class AddressFactory
{
    public Address Create(string street, string city, string province,
                          string postalCode, string country)
    {
        return Address.Create(street, city, province, postalCode, country);
    }
}
