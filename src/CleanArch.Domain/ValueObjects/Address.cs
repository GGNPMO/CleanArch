using CleanArch.Domain.Common;

namespace CleanArch.Domain.ValueObjects;

/// <summary>Value object: a postal address, defined only by its values and immutable once created.</summary>
public sealed record Address
{
    public string Street { get; }
    public string City { get; }
    public string PostalCode { get; }
    public string Country { get; }

    public Address(string street, string city, string postalCode, string country)
    {
        if (string.IsNullOrWhiteSpace(street))
            throw new DomainException("Street is required.");
        if (string.IsNullOrWhiteSpace(city))
            throw new DomainException("City is required.");
        if (string.IsNullOrWhiteSpace(postalCode))
            throw new DomainException("Postal code is required.");
        if (string.IsNullOrWhiteSpace(country) || country.Trim().Length != 2)
            throw new DomainException("Country must be a 2-letter ISO code.");

        Street = street.Trim();
        City = city.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim().ToUpperInvariant();
    }

    public override string ToString() => $"{Street}, {PostalCode} {City}, {Country}";
}
