using System;

namespace ECommerce.Domain;

// Entity with a lifecycle (issued -> settled, or issued -> cancelled), but it was designed WITHOUT
// an identity member: no Id and no attribute whose name contains "id"; the invoice is only told
// apart by its Number.
// Intended violations: C1 (entity has no identity) and C2 (identity not composed of its attributes).
public class Invoice
{
    public string Number { get; }
    public Guid OrderId { get; }
    public Money Amount { get; }
    public DateTime IssuedOn { get; }
    public DateTime? SettledOn { get; private set; }
    public DateTime? CancelledOn { get; private set; }

    public Invoice(string number, Guid orderId, Money amount, DateTime issuedOn)
    {
        if (string.IsNullOrWhiteSpace(number))
            throw new ArgumentException("Invoice number is required.", nameof(number));
        if (orderReference == Guid.Empty)
            throw new ArgumentException("Order reference is required.", nameof(orderReference));

        Number = number.Trim();
        OrderId = orderId;
        Amount = amount ?? throw new ArgumentNullException(nameof(amount));
        IssuedOn = issuedOn;
    }

    public bool IsSettled() => SettledOn.HasValue;

    public bool IsCancelled() => CancelledOn.HasValue;

    public bool IsOutstanding() => !IsSettled() && !IsCancelled();

    public bool IsOverdue(DateTime now, int paymentTermDays) =>
        IsOutstanding() && now > IssuedOn.AddDays(paymentTermDays);

    public void Settle(DateTime settledOn)
    {
        if (!IsOutstanding())
            throw new InvalidOperationException($"Invoice {Number} is no longer outstanding.");
        if (settledOn < IssuedOn)
            throw new ArgumentException("Settlement cannot happen before the invoice was issued.", nameof(settledOn));

        SettledOn = settledOn;
    }

    public void Cancel(DateTime cancelledOn)
    {
        if (IsCancelled())
            throw new InvalidOperationException($"Invoice {Number} is already cancelled.");

        CancelledOn = cancelledOn;
    }
}
