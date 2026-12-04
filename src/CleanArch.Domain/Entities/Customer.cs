using CleanArch.Domain.Common;
using CleanArch.Domain.ValueObjects;

namespace CleanArch.Domain.Entities;

/// <summary>Entity (and aggregate root): a person who can place orders.</summary>
public sealed class Customer : BaseEntity
{
    private Customer() { } // for EF Core

    private Customer(string name, string email, Address? address, DateTime createdAtUtc)
    {
        Name = name;
        Email = email;
        Address = address;
        CreatedAtUtc = createdAtUtc;
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public Address? Address { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? LastModifiedAtUtc { get; private set; }

    public static Customer Create(string name, string email, Address? address, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Customer name is required.");
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new DomainException("A valid customer email is required.");

        return new Customer(name.Trim(), email.Trim(), address, createdAtUtc);
    }

    public void Rename(string name, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Customer name is required.");

        Name = name.Trim();
        LastModifiedAtUtc = nowUtc;
    }

    public void ChangeAddress(Address address, DateTime nowUtc)
    {
        Address = address ?? throw new DomainException("Address is required.");
        LastModifiedAtUtc = nowUtc;
    }

    public void Deactivate(DateTime nowUtc)
    {
        if (!IsActive)
            throw new DomainException("Customer is already inactive.");

        IsActive = false;
        LastModifiedAtUtc = nowUtc;
    }

    public void Reactivate(DateTime nowUtc)
    {
        if (IsActive)
            throw new DomainException("Customer is already active.");

        IsActive = true;
        LastModifiedAtUtc = nowUtc;
    }
}
