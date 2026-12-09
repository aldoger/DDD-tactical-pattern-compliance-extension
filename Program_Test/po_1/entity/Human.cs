using System;

namespace Residency.Domain.Entities;

public class Human
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public int Age { get; private set; }
    public Guid? ResidenceId { get; private set; }

    public Human(Guid id, string name, int age)
    {
        Id = id;
        Name = name;
        Age = age;
    }

    public string Introduce()
    {
        return $"Hello, my name is {Name} and I am {Age} years old.";
    }

    public bool IsAdult()
    {
        return Age >= 18;
    }

    public bool HasResidence()
    {
        return ResidenceId.HasValue;
    }

    public void UpdateProfile(string name, int age)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.", nameof(name));
        if (age < 0)
            throw new ArgumentOutOfRangeException(nameof(age));

        Name = name;
        Age = age;
    }

    public void AssignResidence(Guid residenceId)
    {
        ResidenceId = residenceId;
    }

    public void ClearResidence()
    {
        ResidenceId = null;
    }
}
