using System;
using System.Collections.Generic;
using System.Linq;
using ECommerce.Domain.Events;

namespace ECommerce.Domain;

// Entity / aggregate root of the Order aggregate (OrderLine entities + Address/Money value objects).
// Lifecycle: pending -> paid, or pending -> cancelled.
// Publisher of OrderCreated, OrderPaid and OrderCancelled.
public class Order
{
    private readonly List<OrderLine> _lines = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; }
    public Guid CustomerId { get; }
    public Address ShippingAddress { get; private set; }
    public DateTime CreatedAt { get; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? CancelledAt { get; private set; }
    public string? InvoiceNumber { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public Order(Guid id, Guid customerId, Address shippingAddress, IEnumerable<OrderLine> lines, DateTime createdAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order id is required.", nameof(id));
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer id is required.", nameof(customerId));
        if (lines is null)
            throw new ArgumentNullException(nameof(lines));

        Id = id;
        CustomerId = customerId;
        ShippingAddress = shippingAddress ?? throw new ArgumentNullException(nameof(shippingAddress));
        CreatedAt = createdAt;

        _lines.AddRange(lines);
        if (_lines.Count == 0)
            throw new InvalidOperationException("An order needs at least one line.");
        if (_lines.Select(l => l.UnitPrice.Currency).Distinct().Count() > 1)
            throw new InvalidOperationException("All order lines must use the same currency.");

        var total = Total();
        _domainEvents.Add(new OrderCreated(Id, CustomerId, total.Amount, total.Currency, createdAt));
    }

    public Money Total() =>
        _lines.Aggregate(Money.Zero(_lines[0].UnitPrice.Currency), (sum, line) => sum.Add(line.Subtotal()));

    public bool IsPaid() => PaidAt.HasValue;

    public bool IsCancelled() => CancelledAt.HasValue;

    public bool IsPending() => !IsPaid() && !IsCancelled();

    public string StatusText() => IsPaid() ? "Paid" : IsCancelled() ? "Cancelled" : "Pending";

    public void ChangeShippingAddress(Address newAddress)
    {
        EnsurePending();
        ShippingAddress = newAddress ?? throw new ArgumentNullException(nameof(newAddress));
    }

    public void ChangeLineQuantity(Guid orderLineId, int quantity)
    {
        EnsurePending();
        var line = _lines.FirstOrDefault(l => l.Id == orderLineId)
                   ?? throw new InvalidOperationException("Order line not found.");
        line.ChangeQuantity(quantity);
    }

    public void MarkAsPaid(string invoiceNumber, Money amountPaid, DateTime paidAt)
    {
        EnsurePending();
        if (string.IsNullOrWhiteSpace(invoiceNumber))
            throw new ArgumentException("Invoice number is required.", nameof(invoiceNumber));
        if (amountPaid != Total())
            throw new InvalidOperationException($"Payment {amountPaid} does not match order total {Total()}.");

        PaidAt = paidAt;
        InvoiceNumber = invoiceNumber;
        _domainEvents.Add(new OrderPaid(Id, invoiceNumber, amountPaid.Amount, amountPaid.Currency));
    }

    public void Cancel(string reason, DateTime cancelledAt)
    {
        EnsurePending();
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A cancellation reason is required.", nameof(reason));

        CancelledAt = cancelledAt;
        CancellationReason = reason.Trim();
        _domainEvents.Add(new OrderCancelled(Id, CancellationReason, cancelledAt));
    }

    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    private void EnsurePending()
    {
        if (!IsPending())
            throw new InvalidOperationException($"Order {Id} is already {StatusText()}.");
    }
}
