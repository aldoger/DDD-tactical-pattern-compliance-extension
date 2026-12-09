using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Repositories;

// The backing store is injected through the primary constructor, so the repository keeps no attributes.
public class InMemoryCartRepository(IDictionary<Guid, Cart> store) : ICartRepository
{
    public Cart? GetById(Guid id) => store.TryGetValue(id, out var cart) ? cart : null;

    public IReadOnlyList<Cart> GetAll() => store.Values.ToList();

    public void Add(Cart cart)
    {
        if (store.ContainsKey(cart.Id))
            throw new InvalidOperationException($"Cart {cart.Id} already exists.");
        store[cart.Id] = cart;
    }

    public void Update(Cart cart)
    {
        if (!store.ContainsKey(cart.Id))
            throw new KeyNotFoundException($"Cart {cart.Id} not found.");
        store[cart.Id] = cart;
    }

    public void Remove(Guid id) => store.Remove(id);

    public Cart? GetByCustomer(Guid customerId) =>
        store.Values.FirstOrDefault(c => c.CustomerId == customerId);
}
