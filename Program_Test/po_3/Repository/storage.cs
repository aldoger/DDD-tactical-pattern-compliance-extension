using System;
using System.Collections.Generic;

namespace Library.Domain.Repositories;

// In-memory backing store shared by the in-memory repositories.
public sealed class LibraryStorage
{
    public IDictionary<Guid, Book> Books { get; } = new Dictionary<Guid, Book>();
    public IDictionary<Guid, Member> Members { get; } = new Dictionary<Guid, Member>();
    public IDictionary<Guid, Loan> Loans { get; } = new Dictionary<Guid, Loan>();
}
