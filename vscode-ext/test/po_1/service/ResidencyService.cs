using System;
using Residency.Domain.Factories;

namespace Residency.Domain.Services;

public class ResidencyService
{
    public HumanFactory humanFactory;
    public void MoveIn(Human human, Residence residence)
    {
        Require(human, residence);

        if (human.HasResidence())
            throw new InvalidOperationException("Human already has a residence. Use Transfer instead.");
        if (residence.IsFull())
            throw new InvalidOperationException("Residence is full.");
        if (residence.IsEmpty() && !human.IsAdult())
            throw new InvalidOperationException("The first resident (head of household) must be an adult.");

        residence.AddResident(human.Id);
        human.AssignResidence(residence.Id);
    }

    public void MoveOut(Human human, Residence residence)
    {
        Require(human, residence);

        if (human.ResidenceId != residence.Id)
            throw new InvalidOperationException("Human does not live in this residence.");

        residence.RemoveResident(human.Id);
        human.ClearResidence();
    }

    public void Transfer(Human human, Residence from, Residence to)
    {
        Require(human, from);
        if (to is null) throw new ArgumentNullException(nameof(to));

        if (from.Id == to.Id)
            throw new InvalidOperationException("Source and destination residence are the same.");
        if (human.ResidenceId != from.Id)
            throw new InvalidOperationException("Human does not live in the source residence.");

        if (to.IsFull())
            throw new InvalidOperationException("Destination residence is full.");
        if (to.IsEmpty() && !human.IsAdult())
            throw new InvalidOperationException("The first resident (head of household) must be an adult.");

        from.RemoveResident(human.Id);
        to.AddResident(human.Id);
        human.AssignResidence(to.Id);
    }

    public void AppointHead(Human human, Residence residence)
    {
        Require(human, residence);

        if (!human.IsAdult())
            throw new InvalidOperationException("Head of household must be an adult.");

        residence.AssignHead(human.Id);
    }

    private static void Require(Human human, Residence residence)
    {
        if (human is null) throw new ArgumentNullException(nameof(human));
        if (residence is null) throw new ArgumentNullException(nameof(residence));
    }
}
