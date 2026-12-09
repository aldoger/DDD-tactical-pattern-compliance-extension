using System;
using Library.Domain.Events;

namespace Library.Domain;

// Published by Loan.IssueFine, handled by NotifyMemberWhenFineIssued.
// Immutable: every member is get-only.
public sealed class FineIssued : IDomainEvent
{
    public Guid Id { get; }
    public Guid LoanId { get; }
    public Guid MemberId { get; }
    public decimal Amount { get; }
    public string Currency { get; }
    public DateTime OccurredAt { get; }

    public FineIssued(Guid loanId, Guid memberId, decimal amount, string currency, DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        LoanId = loanId;
        MemberId = memberId;
        Amount = amount;
        Currency = currency;
        OccurredAt = occurredAt;
    }
}
