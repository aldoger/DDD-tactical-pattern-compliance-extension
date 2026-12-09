using System;
using System.Collections.Generic;
using System.Linq;

namespace Library.Domain.Repositories;

// The backing store is injected through the primary constructor, so the repository keeps no attributes.
public class InMemoryBookRepository(IDictionary<Guid, Book> store) : IBookRepository
{
    public Book? GetById(Guid id) => store.TryGetValue(id, out var book) ? book : null;

    public Book? GetByIsbn(ISBN isbn) => store.Values.FirstOrDefault(b => b.Isbn.Equals(isbn));

    public IReadOnlyList<Book> GetAll() => store.Values.ToList();

    public IReadOnlyList<Book> GetByGenre(Genre genre) =>
        store.Values.Where(b => b.IsOfGenre(genre)).OrderBy(b => b.Title).ToList();

    public void Add(Book book)
    {
        if (store.ContainsKey(book.Id))
            throw new InvalidOperationException($"Book {book.Id} already exists.");
        store[book.Id] = book;
    }

    public void Update(Book book)
    {
        if (!store.ContainsKey(book.Id))
            throw new KeyNotFoundException($"Book {book.Id} not found.");
        store[book.Id] = book;
    }

    public void Remove(Guid id) => store.Remove(id);
}
