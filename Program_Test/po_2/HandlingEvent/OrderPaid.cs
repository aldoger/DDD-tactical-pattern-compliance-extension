using System;

namespace ECommerce.Domain.Events;

// Published by Order.MarkAsPaid, handled by SettleInvoiceWhenOrderPaid.
// Intended violations: C7 (no DateTime member recording when the payment happened)
// and C8 (every member has a public setter).
public class OrderPaid : IDomainEvent
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string InvoiceNumber { get; set; }
    public decimal AmountPaid { get; set; }
    public string Currency { get; set; }

    public OrderPaid(Guid orderId, string invoiceNumber, decimal amountPaid, string currency)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        InvoiceNumber = invoiceNumber;
        AmountPaid = amountPaid;
        Currency = currency;
    }
}
