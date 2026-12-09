using System;

namespace ECommerce.Domain.Events;

// Published by Cart.AddProduct, handled by TrackDemandWhenProductAddedToCart.
// Compliant event: has an identity, a timestamp and is immutable.
public sealed class ProductAddToCart : IDomainEvent
{
    public Guid Id { get; }
    public Guid CartId { get; }
    public Guid CustomerId { get; }
    public Guid ProductId { get; }
    public int Quantity { get; }
    public DateTime OccurredOn { get; }

    public ProductAddToCart(Guid cartId, Guid customerId, Guid productId, int quantity, DateTime occurredOn)
    {
        Id = Guid.NewGuid();
        CartId = cartId;
        CustomerId = customerId;
        ProductId = productId;
        Quantity = quantity;
        OccurredOn = occurredOn;
    }
}
