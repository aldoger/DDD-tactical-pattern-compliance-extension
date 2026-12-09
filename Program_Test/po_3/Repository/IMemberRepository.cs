using System;
using System.Collections.Generic;

namespace Library.Domain.Repositories;

public interface IMemberRepository
{
    Member? GetById(Guid id);
    Member? GetByEmail(Email email);
    IReadOnlyList<Member> GetAll();
    void Add(Member member);
    void Update(Member member);
    void Remove(Guid id);
}
