using System;

namespace ECommerce.Domain.Events;

// Published by Order.Cancel, handled by RestockWhenOrderCancelled.
// Intended violation C8: every member has a public setter.
public class OrderCancelled : IDomainEvent
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string Reason { get; set; }
    public DateTime Date { get; set; }

    public OrderCancelled(Guid orderId, string reason, DateTime date)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        Reason = reason;
        Date = date;
    }
}
