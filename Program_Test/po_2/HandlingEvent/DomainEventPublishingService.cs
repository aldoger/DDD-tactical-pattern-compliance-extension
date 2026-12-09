using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace ECommerce.Domain.Events;

// In-process publisher: every handler that implements IDomainEventHandler<T> for the
// event's runtime type receives the event.
public class DomainEventPublishingService(IEnumerable<object> handlers) : IDomainEventPublisher
{
    public void Publish(IDomainEvent domainEvent)
    {
        if (domainEvent is null) throw new ArgumentNullException(nameof(domainEvent));

        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(domainEvent.GetType());
        var handle = handlerType.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle))!;

        foreach (var handler in handlers)
        {
            if (!handlerType.IsInstanceOfType(handler)) continue;
            try
            {
                handle.Invoke(handler, new object[] { domainEvent });
            }
            catch (TargetInvocationException ex) when (ex.InnerException is not null)
            {
                // surface the handler's own exception instead of the reflection wrapper
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            }
        }
    }
}
