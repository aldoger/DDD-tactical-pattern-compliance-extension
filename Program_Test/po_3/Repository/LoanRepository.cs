using System;
using System.Collections.Generic;
using System.Linq;

namespace Library.Domain.Repositories;

public class InMemoryLoanRepository(IDictionary<Guid, Loan> store) : ILoanRepository
{
    public Loan? GetById(Guid id) => store.TryGetValue(id, out var loan) ? loan : null;

    public IReadOnlyList<Loan> GetAll() => store.Values.ToList();

    public IReadOnlyList<Loan> GetByMember(Guid memberId) =>
        store.Values.Where(l => l.MemberId == memberId).OrderBy(l => l.Period.Start).ToList();

    public IReadOnlyList<Loan> GetOverdue(DateTime now) =>
        store.Values.Where(l => l.IsOpen() && l.IsOverdue(now)).ToList();

    public void Add(Loan loan)
    {
        if (store.ContainsKey(loan.Id))
            throw new InvalidOperationException($"Loan {loan.Id} already exists.");
        store[loan.Id] = loan;
    }

    public void Update(Loan loan)
    {
        if (!store.ContainsKey(loan.Id))
            throw new KeyNotFoundException($"Loan {loan.Id} not found.");
        store[loan.Id] = loan;
    }

    public void Remove(Guid id) => store.Remove(id);
}
