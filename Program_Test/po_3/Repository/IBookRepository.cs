using System;
using System.Collections.Generic;

namespace Library.Domain.Repositories;

public interface IBookRepository
{
    Book? GetById(Guid id);
    Book? GetByIsbn(ISBN isbn);
    IReadOnlyList<Book> GetAll();
    IReadOnlyList<Book> GetByGenre(Genre genre);
    void Add(Book book);
    void Update(Book book);
    void Remove(Guid id);
}
