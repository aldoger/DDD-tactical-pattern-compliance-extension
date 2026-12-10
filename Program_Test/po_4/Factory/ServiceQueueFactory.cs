using System;
using VehicleService.Domain;
using VehicleService.Domain.vo;

namespace VehicleService.Factory;

// Factory for the parts of the ServiceQueue aggregate.
// Intended violation C15: it returns a plain object picked by a string key, so it never states
// whether it builds a value object, an entity or an aggregate root.
// (It also never creates ServiceQueue itself - see C22.)
public class ServiceQueueFactory
{
    public object Create(string kind, params object[] args)
    {
        if (args is null) throw new ArgumentNullException(nameof(args));

        return kind switch
        {
            "number" => new QueueNumber((string)args[0], (uint)args[1]),
            "ticket" => new QueueTicket(Guid.NewGuid(), (Guid)args[0], (QueueNumber)args[1], (DateTime)args[2]),
            _ => throw new ArgumentException($"Unknown kind '{kind}'.", nameof(kind))
        };
    }
}
