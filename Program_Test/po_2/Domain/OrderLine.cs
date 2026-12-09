using System;

namespace ECommerce.Domain;

// Entity, part of the Order aggregate. Only reachable through its Order root.
public class OrderLine
{
    public Guid Id { get; }
    public Guid ProductId { get; }
    public string ProductName { get; }
    public Money UnitPrice { get; }
    public int Quantity { get; private set; }

    public OrderLine(Guid id, Guid productId, string productName, Money unitPrice, int quantity)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Order line id is required.", nameof(id));
        if (productId == Guid.Empty)
            throw new ArgumentException("Product id is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(productName))
            throw new ArgumentException("Product name is required.", nameof(productName));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        Id = id;
        ProductId = productId;
        ProductName = productName.Trim();
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        Quantity = quantity;
    }

    public Money Subtotal() => UnitPrice.Multiply(Quantity);

    public void ChangeQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        Quantity = quantity;
    }
}
