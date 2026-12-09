using System;

namespace Library.Domain;

// Entity, part of the Loan aggregate: one borrowed title inside a loan.
// Only meant to be reached through its Loan root.
public class LoanItem
{
    public Guid Id { get; }
    public Guid BookId { get; }
    public string BookTitle { get; }
    public DateTime DueDate { get; private set; }
    public DateTime? ReturnedAt { get; private set; }
    public CopyCondition? ConditionOnReturn { get; private set; }
    public int RenewalCount { get; private set; }

    public LoanItem(Guid id, Guid bookId, string bookTitle, DateTime dueDate)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Loan item id is required.", nameof(id));
        if (bookId == Guid.Empty)
            throw new ArgumentException("Book id is required.", nameof(bookId));
        if (string.IsNullOrWhiteSpace(bookTitle))
            throw new ArgumentException("Book title is required.", nameof(bookTitle));

        Id = id;
        BookId = bookId;
        BookTitle = bookTitle.Trim();
        DueDate = dueDate;
    }

    public bool IsReturned() => ReturnedAt.HasValue;

    public bool IsOverdue(DateTime now) => (ReturnedAt ?? now) > DueDate;

    public int DaysOverdue(DateTime now)
    {
        var end = ReturnedAt ?? now;
        return end <= DueDate ? 0 : (int)Math.Ceiling((end - DueDate).TotalDays);
    }

    public void Return(CopyCondition condition, DateTime returnedAt)
    {
        if (IsReturned())
            throw new InvalidOperationException($"'{BookTitle}' was already returned.");
        ReturnedAt = returnedAt;
        ConditionOnReturn = condition;
    }

    public void Renew(int days, int maxRenewals, DateTime now)
    {
        if (IsReturned())
            throw new InvalidOperationException($"'{BookTitle}' was already returned.");
        if (IsOverdue(now))
            throw new InvalidOperationException($"'{BookTitle}' is overdue and cannot be renewed.");
        if (RenewalCount >= maxRenewals)
            throw new InvalidOperationException($"'{BookTitle}' reached the renewal limit of {maxRenewals}.");
        DueDate = DueDate.AddDays(days);
        RenewalCount++;
    }
}
