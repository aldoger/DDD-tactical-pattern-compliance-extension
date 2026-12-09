using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain.Events;

namespace Library.Domain;

// Entity / aggregate root of the Loan aggregate (LoanItem entities + DateRange/Money value objects).
// Lifecycle: open -> closed. References the member and books by id only.
// Publisher of FineIssued.
public class Loan
{
    private readonly List<LoanItem> _items = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; }
    public Guid MemberId { get; }
    public DateRange Period { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public Money? Fine { get; private set; }
    public bool FinePaid { get; private set; }

    public IReadOnlyList<LoanItem> Items => _items;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public Loan(Guid id, Guid memberId, DateRange period)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Loan id is required.", nameof(id));
        if (memberId == Guid.Empty)
            throw new ArgumentException("Member id is required.", nameof(memberId));

        Id = id;
        MemberId = memberId;
        Period = period ?? throw new ArgumentNullException(nameof(period));
    }

    public bool IsOpen() => !ClosedAt.HasValue;

    public bool IsOverdue(DateTime now) => _items.Any(i => !i.IsReturned() && i.IsOverdue(now));

    public bool HasOutstandingFine() => Fine is not null && !Fine.IsZero() && !FinePaid;

    public int OutstandingItems() => _items.Count(i => !i.IsReturned());

    public void AddItem(Guid bookId, string bookTitle)
    {
        EnsureOpen();
        if (_items.Any(i => i.BookId == bookId && !i.IsReturned()))
            throw new InvalidOperationException($"'{bookTitle}' is already part of this loan.");
        _items.Add(new LoanItem(Guid.NewGuid(), bookId, bookTitle, Period.End));
    }

    public void ReturnItem(Guid bookId, CopyCondition condition, DateTime returnedAt)
    {
        EnsureOpen();
        var item = _items.FirstOrDefault(i => i.BookId == bookId && !i.IsReturned())
                   ?? throw new InvalidOperationException($"Book {bookId} is not outstanding on loan {Id}.");
        item.Return(condition, returnedAt);
    }

    public void Renew(int days, int maxRenewals, DateTime now)
    {
        EnsureOpen();
        foreach (var item in _items.Where(i => !i.IsReturned()))
            item.Renew(days, maxRenewals, now);
        Period = Period.ExtendBy(days);
    }

    public void IssueFine(Money amount, DateTime now)
    {
        if (amount is null) throw new ArgumentNullException(nameof(amount));
        if (amount.IsZero()) return;

        Fine = Fine is null ? amount : Fine.Add(amount);
        FinePaid = false;
        _domainEvents.Add(new FineIssued(Id, MemberId, amount.Amount, amount.Currency, now));
    }

    public void PayFine()
    {
        if (!HasOutstandingFine())
            throw new InvalidOperationException($"Loan {Id} has no outstanding fine.");
        FinePaid = true;
    }

    public void Close(DateTime now)
    {
        EnsureOpen();
        if (OutstandingItems() > 0)
            throw new InvalidOperationException($"Loan {Id} still has {OutstandingItems()} book(s) out.");
        ClosedAt = now;
    }

    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    private void EnsureOpen()
    {
        if (!IsOpen())
            throw new InvalidOperationException($"Loan {Id} is already closed.");
    }
}
