using System;
using ECommerce.Domain.Repositories;

namespace ECommerce.Domain.Events.Handlers;

// Subscriber of OrderPaid: the invoice issued for the order is settled.
// OrderPaid carries no timestamp (C7), so the handler can only use the time it runs.
public class SettleInvoiceWhenOrderPaid(IInvoiceRepository invoices) : IDomainEventHandler<OrderPaid>
{
    public void Handle(OrderPaid domainEvent)
    {
        var invoice = invoices.GetByNumber(domainEvent.InvoiceNumber)
                      ?? throw new InvalidOperationException($"Invoice {domainEvent.InvoiceNumber} not found.");

        invoice.Settle(DateTime.UtcNow);
        invoices.Update(invoice);
    }
}
