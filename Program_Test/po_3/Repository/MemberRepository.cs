using System;
using System.Collections.Generic;
using System.Linq;

namespace Library.Domain.Repositories;

public class InMemoryMemberRepository(IDictionary<Guid, Member> store) : IMemberRepository
{
    public Member? GetById(Guid id) => store.TryGetValue(id, out var member) ? member : null;

    public Member? GetByEmail(Email email) => store.Values.FirstOrDefault(m => m.Email.Equals(email));

    public IReadOnlyList<Member> GetAll() => store.Values.ToList();

    public void Add(Member member)
    {
        if (store.ContainsKey(member.Id))
            throw new InvalidOperationException($"Member {member.Id} already exists.");
        if (GetByEmail(member.Email) is not null)
            throw new InvalidOperationException($"Email {member.Email} is already registered.");
        store[member.Id] = member;
    }

    public void Update(Member member)
    {
        if (!store.ContainsKey(member.Id))
            throw new KeyNotFoundException($"Member {member.Id} not found.");
        store[member.Id] = member;
    }

    public void Remove(Guid id) => store.Remove(id);
}
