using System;
using Library.Domain.Events;

namespace Library.Domain;

// Published by Book.LendCopy, handled by RegisterLoanWhenBookBorrowed.
// Immutable: every member is get-only.
public sealed class BookBorrowed : IDomainEvent
{
    public Guid Id { get; }
    public Guid BookId { get; }
    public Guid MemberId { get; }
    public Guid LoanId { get; }
    public string Isbn { get; }
    public DateTime DueDate { get; }
    public DateTime OccurredAt { get; }

    public BookBorrowed(Guid bookId, Guid memberId, Guid loanId, string isbn, DateTime dueDate, DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        MemberId = memberId;
        LoanId = loanId;
        Isbn = isbn;
        DueDate = dueDate;
        OccurredAt = occurredAt;
    }
}
