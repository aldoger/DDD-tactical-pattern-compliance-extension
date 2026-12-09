using System;
using System.Collections.Generic;
using System.Linq;

namespace Library.Domain;

public enum MembershipTier
{
    Basic,
    Premium
}

// Entity / aggregate root of the Member aggregate (Email/Address value objects).
// Intended violation C19: Member holds Loan objects directly instead of referring to them by id,
// so the Loan aggregate is reachable from outside its own boundary.
public class Member
{
    private readonly List<Loan> _loans = new();

    public Guid Id { get; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public Email Email { get; private set; }
    public Address Address { get; private set; }
    public MembershipTier Tier { get; private set; }
    public DateTime JoinedAt { get; }
    public bool IsSuspended { get; private set; }

    public IReadOnlyList<Loan> Loans => _loans;

    public Member(Guid id, string firstName, string lastName, Email email, Address address, MembershipTier tier, DateTime joinedAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Member id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required.", nameof(firstName));
        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required.", nameof(lastName));

        Id = id;
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email ?? throw new ArgumentNullException(nameof(email));
        Address = address ?? throw new ArgumentNullException(nameof(address));
        Tier = tier;
        JoinedAt = joinedAt;
    }

    public string FullName() => $"{FirstName} {LastName}";

    public IEnumerable<Loan> ActiveLoans() => _loans.Where(l => l.IsOpen());

    public int BooksOnLoan() => ActiveLoans().Sum(l => l.OutstandingItems());

    public bool HasOverdueLoan(DateTime now) => ActiveLoans().Any(l => l.IsOverdue(now));

    public bool HasUnpaidFine() => _loans.Any(l => l.HasOutstandingFine());

    public void AttachLoan(Loan loan)
    {
        if (loan is null) throw new ArgumentNullException(nameof(loan));
        if (loan.MemberId != Id)
            throw new InvalidOperationException($"Loan {loan.Id} does not belong to member {Id}.");
        if (IsSuspended)
            throw new InvalidOperationException($"Member {FullName()} is suspended.");
        if (_loans.All(l => l.Id != loan.Id))
            _loans.Add(loan);
    }

    public void ChangeEmail(Email email) => Email = email ?? throw new ArgumentNullException(nameof(email));

    public void MoveTo(Address address) => Address = address ?? throw new ArgumentNullException(nameof(address));

    public void Upgrade() => Tier = MembershipTier.Premium;

    public void Suspend() => IsSuspended = true;

    public void Reinstate()
    {
        if (HasUnpaidFine())
            throw new InvalidOperationException($"Member {FullName()} still has unpaid fines.");
        IsSuspended = false;
    }
}
