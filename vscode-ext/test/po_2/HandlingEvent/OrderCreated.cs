using System;

namespace ECommerce.Domain.Events;

// Published by Order (constructor), handled by ClearCartWhenOrderCreated.
// Intended violation C8: every member can be changed after the event was raised.
public class OrderCreated : IDomainEvent
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid CustomerId { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; }
    public DateTime Date;

    public OrderCreated(Guid orderId, Guid customerId, decimal totalAmount, string currency, DateTime date)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        CustomerId = customerId;
        TotalAmount = totalAmount;
        Currency = currency;
        Date = date;
    }
}
