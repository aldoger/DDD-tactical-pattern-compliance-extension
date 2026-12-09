using System;

namespace ECommerce.Domain.Services;

// Domain service: paying an order issues an Invoice and marks the Order as paid,
// a rule that spans two aggregates. Stateless.
public class PaymentService
{
    public Invoice Pay(Order order, Money payment, DateTime now)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));
        if (payment is null) throw new ArgumentNullException(nameof(payment));

        if (!order.IsPending())
            throw new InvalidOperationException($"Order {order.Id} is {order.StatusText()} and cannot be paid.");
        if (payment != order.Total())
            throw new InvalidOperationException($"Payment {payment} does not match order total {order.Total()}.");

        var invoice = Factory.CreateInvoice(order, now);
        order.MarkAsPaid(invoice.Number, payment, now);
        return invoice;
    }

    public void Refund(Order order, Invoice invoice, string reason, DateTime now)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));
        if (invoice is null) throw new ArgumentNullException(nameof(invoice));
        if (invoice.OrderReference != order.Id)
            throw new InvalidOperationException("Invoice does not belong to this order.");

        invoice.Cancel(now);
        order.Cancel(reason, now);
    }
}
