using System;
using Library.Domain.Events;

namespace Library.Domain;

// Published by Book.ReceiveCopy, handled by CloseLoanItemWhenBookReturned.
// Intended violation C8: the event is mutable, every member has a public setter.
public class BookReturned : IDomainEvent
{
    public Guid Id { get; set; }
    public Guid BookId { get; set; }
    public Guid LoanId { get; set; }
    public CopyCondition ConditionOnReturn { get; set; }
    public DateTime OccurredAt { get; set; }

    public BookReturned(Guid bookId, Guid loanId, CopyCondition conditionOnReturn, DateTime occurredAt)
    {
        Id = Guid.NewGuid();
        BookId = bookId;
        LoanId = loanId;
        ConditionOnReturn = conditionOnReturn;
        OccurredAt = occurredAt;
    }
}
