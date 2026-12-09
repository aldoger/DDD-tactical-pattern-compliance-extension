using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain.Events;

namespace Library.Domain;

// Entity / aggregate root of the Book aggregate (BookCopy entities + ISBN/Author value objects).
// Publisher of BookBorrowed and BookReturned.
public class Book
{
    private readonly List<BookCopy> _copies = new();
    private readonly List<Author> _authors = new();
    private readonly HashSet<Genre> _genres = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; }
    public string Title { get; private set; }
    public ISBN Isbn { get; }
    public DateTime PublishDate { get; }

    public IReadOnlyList<BookCopy> Copies => _copies;
    public IReadOnlyList<Author> Authors => _authors;
    public IReadOnlyCollection<Genre> Genres => _genres;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public Book(Guid id, string title, ISBN isbn, DateTime publishDate, IEnumerable<Author> authors, IEnumerable<Genre> genres)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Book id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));

        Id = id;
        Title = title.Trim();
        Isbn = isbn ?? throw new ArgumentNullException(nameof(isbn));
        PublishDate = publishDate;

        _authors.AddRange(authors ?? throw new ArgumentNullException(nameof(authors)));
        if (_authors.Count == 0)
            throw new InvalidOperationException("A book needs at least one author.");
        foreach (var genre in genres ?? Enumerable.Empty<Genre>())
            _genres.Add(genre);
    }

    public int AvailableCopies() => _copies.Count(c => c.IsAvailable());

    public bool HasAvailableCopy() => AvailableCopies() > 0;

    public bool IsOfGenre(Genre genre) => _genres.Contains(genre);

    public void Retitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Title is required.", nameof(title));
        Title = title.Trim();
    }

    public void AddCopy(string shelfLocation, CopyCondition condition, DateTime acquiredAt)
    {
        _copies.Add(new BookCopy(shelfLocation, condition, acquiredAt));
    }

    // Lends the first available copy for the given loan.
    public void LendCopy(Guid memberId, Guid loanId, DateTime dueDate, DateTime now)
    {
        var copy = _copies.FirstOrDefault(c => c.IsAvailable())
                   ?? throw new InvalidOperationException($"No copy of '{Title}' is available.");
        copy.CheckOut();
        _domainEvents.Add(new BookBorrowed(Id, memberId, loanId, Isbn.ToString(), dueDate, now));
    }

    // Without an identity on BookCopy (C1) the root cannot know which copy comes back,
    // so the first borrowed one is checked in.
    public void ReceiveCopy(Guid loanId, CopyCondition conditionOnReturn, DateTime now)
    {
        var copy = _copies.FirstOrDefault(c => c.IsBorrowed())
                   ?? throw new InvalidOperationException($"No copy of '{Title}' is currently borrowed.");
        copy.CheckIn(conditionOnReturn);
        _domainEvents.Add(new BookReturned(Id, loanId, conditionOnReturn, now));
    }

    public void ReportCopyLost()
    {
        var copy = _copies.FirstOrDefault(c => c.IsBorrowed())
                   ?? throw new InvalidOperationException($"No copy of '{Title}' is currently borrowed.");
        copy.MarkLost();
    }

    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }
}
