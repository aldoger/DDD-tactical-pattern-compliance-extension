using System;
using System.Linq;
using Library.Domain.Repositories;
using Library.Domain.Services;

namespace Library.Domain.Events.Handlers;

// Subscriber of BookReturned: the matching loan item is returned and fined, and the loan
// is closed once every book is back.
public class CloseLoanItemWhenBookReturned(ILoanRepository loans, FineCalculationService fines)
    : IDomainEventHandler<BookReturned>
{
    public void Handle(BookReturned domainEvent)
    {
        var loan = loans.GetById(domainEvent.LoanId)
                   ?? throw new InvalidOperationException($"Loan {domainEvent.LoanId} not found.");
        var item = loan.Items.FirstOrDefault(i => i.BookId == domainEvent.BookId && !i.IsReturned())
                   ?? throw new InvalidOperationException($"Book {domainEvent.BookId} is not outstanding on loan {loan.Id}.");

        fines.SettleReturn(loan, item, domainEvent.ConditionOnReturn, domainEvent.OccurredAt);

        if (loan.OutstandingItems() == 0)
            loan.Close(domainEvent.OccurredAt);
        loans.Update(loan);
    }
}
