using System;
using System.Collections.Generic;
using Library.Domain;

namespace Library.Domain.Factories;

// Factory for the aggregate roots of the library domain.
// A Loan and its LoanItem parts are created together, so the items belong to that loan only.
public static class LoanFactory
{
    public static Member CreateMember(string firstName, string lastName, string email, Address address,
        MembershipTier tier, DateTime joinedAt)
    {
        return new Member(Guid.NewGuid(), firstName, lastName, new Email(email), address, tier, joinedAt);
    }

    public static Book CreateBook(string title, string isbn, DateTime publishDate,
        IEnumerable<Author> authors, IEnumerable<Genre> genres)
    {
        return new Book(Guid.NewGuid(), title, new ISBN(isbn), publishDate, authors, genres);
    }

    public static Loan CreateLoan(Member member, IEnumerable<Book> books, int loanDays, DateTime now)
    {
        if (member is null) throw new ArgumentNullException(nameof(member));
        if (books is null) throw new ArgumentNullException(nameof(books));

        var loan = new Loan(Guid.NewGuid(), member.Id, DateRange.StartingAt(now, loanDays));
        foreach (var book in books)
            loan.AddItem(book.Id, book.Title);

        if (loan.Items.Count == 0)
            throw new InvalidOperationException("A loan needs at least one book.");
        return loan;
    }
}
