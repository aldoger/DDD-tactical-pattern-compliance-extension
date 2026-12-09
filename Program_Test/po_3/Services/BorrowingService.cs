using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain;
using Library.Domain.Factories;

namespace Library.Domain.Services;

// Domain service: borrowing books creates a Loan and checks a copy of every Book out,
// a rule that spans the Member, Book and Loan aggregates. Stateless.
public class BorrowingService
{
    public Loan Borrow(Member member, IEnumerable<Book> books, LoanPolicyService policy, DateTime now)
    {
        if (member is null) throw new ArgumentNullException(nameof(member));
        if (policy is null) throw new ArgumentNullException(nameof(policy));
        var titles = books?.ToList() ?? throw new ArgumentNullException(nameof(books));

        policy.EnsureCanBorrow(member, titles, now);

        var loan = LoanFactory.CreateLoan(member, titles, policy.LoanPeriodDays(member), now);
        foreach (var book in titles)
            book.LendCopy(member.Id, loan.Id, loan.Period.End, now);

        return loan;
    }

    public void Return(Loan loan, Book book, CopyCondition condition, DateTime now)
    {
        if (loan is null) throw new ArgumentNullException(nameof(loan));
        if (book is null) throw new ArgumentNullException(nameof(book));
        if (loan.Items.All(i => i.BookId != book.Id || i.IsReturned()))
            throw new InvalidOperationException($"'{book.Title}' is not outstanding on loan {loan.Id}.");

        book.ReceiveCopy(loan.Id, condition, now);
    }

    public void Renew(Member member, Loan loan, LoanPolicyService policy, DateTime now)
    {
        if (member is null) throw new ArgumentNullException(nameof(member));
        if (loan is null) throw new ArgumentNullException(nameof(loan));
        if (loan.MemberId != member.Id)
            throw new InvalidOperationException($"Loan {loan.Id} does not belong to member {member.Id}.");

        loan.Renew(policy.LoanPeriodDays(member), policy.MaxRenewals(member), now);
    }
}
