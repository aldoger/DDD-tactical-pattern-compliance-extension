using System;
using System.Collections.Generic;
using ECommerce.Domain.Events;

namespace ECommerce.Domain;

// Entity / aggregate root of the Cart aggregate. Products are referenced by id only.
// Publisher of ProductAddToCart.
public class Cart
{
    private readonly Dictionary<Guid, int> _items = new();
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; }
    public Guid CustomerId { get; }

    public IReadOnlyDictionary<Guid, int> Items => _items;
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents;

    public Cart(Guid id, Guid customerId)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Cart id is required.", nameof(id));
        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer id is required.", nameof(customerId));

        Id = id;
        CustomerId = customerId;
    }

    public bool IsEmpty() => _items.Count == 0;

    public int QuantityOf(Guid productId) => _items.TryGetValue(productId, out var quantity) ? quantity : 0;

    public void AddProduct(Guid productId, int quantity = 1)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("Product id is required.", nameof(productId));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity));

        _items[productId] = QuantityOf(productId) + quantity;
        _domainEvents.Add(new ProductAddToCart(Id, CustomerId, productId, quantity, DateTime.UtcNow));
    }

    public void RemoveProduct(Guid productId)
    {
        if (!_items.Remove(productId))
            throw new InvalidOperationException("Product is not in the cart.");
    }

    public void RemoveAllProduct()
    {
        _items.Clear();
    }

    public IReadOnlyList<IDomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }
}
