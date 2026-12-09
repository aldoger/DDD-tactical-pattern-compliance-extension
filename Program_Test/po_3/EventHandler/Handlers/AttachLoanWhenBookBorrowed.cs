using System;
using Library.Domain.Repositories;

namespace Library.Domain.Events.Handlers;

// Subscriber of BookBorrowed: the new loan is attached to the borrowing member.
public class AttachLoanWhenBookBorrowed(IMemberRepository members, ILoanRepository loans)
    : IDomainEventHandler<BookBorrowed>
{
    public void Handle(BookBorrowed domainEvent)
    {
        var member = members.GetById(domainEvent.MemberId)
                     ?? throw new InvalidOperationException($"Member {domainEvent.MemberId} not found.");
        var loan = loans.GetById(domainEvent.LoanId)
                   ?? throw new InvalidOperationException($"Loan {domainEvent.LoanId} not found.");

        member.AttachLoan(loan);
        members.Update(member);
    }
}
