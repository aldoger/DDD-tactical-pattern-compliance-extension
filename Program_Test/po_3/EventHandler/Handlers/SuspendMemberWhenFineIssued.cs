using System;
using Library.Domain.Repositories;

namespace Library.Domain.Events.Handlers;

// Subscriber of FineIssued: a member with an unpaid fine is suspended until it is paid.
public class SuspendMemberWhenFineIssued(IMemberRepository members) : IDomainEventHandler<FineIssued>
{
    public void Handle(FineIssued domainEvent)
    {
        var member = members.GetById(domainEvent.MemberId)
                     ?? throw new InvalidOperationException($"Member {domainEvent.MemberId} not found.");

        member.Suspend();
        members.Update(member);
    }
}
