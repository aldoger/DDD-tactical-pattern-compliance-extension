using System;
using Residency.Domain.Entities;

namespace Residency.Domain.Factories;

public class HumanFactory
{
    public Human Create(string name, int age)
    {
        Validate(name, age);
        return new Human(Guid.NewGuid(), name.Trim(), age);
    }

    public Human Reconstitute(Guid id, string name, int age, Guid? residenceId)
    {
        Validate(name, age);
        var human = new Human(id, name.Trim(), age);
        if (residenceId.HasValue)
            human.AssignResidence(residenceId.Value);
        return human;
    }

    private static void Validate(string name, int age)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (age < 0)
            throw new ArgumentOutOfRangeException(nameof(age));
    }
}
