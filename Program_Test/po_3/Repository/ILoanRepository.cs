using System;
using System.Collections.Generic;

namespace Library.Domain.Repositories;

public interface ILoanRepository
{
    Loan? GetById(Guid id);
    IReadOnlyList<Loan> GetAll();
    IReadOnlyList<Loan> GetByMember(Guid memberId);
    IReadOnlyList<Loan> GetOverdue(DateTime now);
    void Add(Loan loan);
    void Update(Loan loan);
    void Remove(Guid id);
}
