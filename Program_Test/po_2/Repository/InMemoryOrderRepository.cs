using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Repositories;

// The backing store is injected through the primary constructor, so the repository keeps no attributes.
public class InMemoryOrderRepository(IDictionary<Guid, Order> store) : IOrderRepository
{
    public Order? GetById(Guid id) => store.TryGetValue(id, out var order) ? order : null;

    public IReadOnlyList<Order> GetAll() => store.Values.ToList();

    public void Add(Order order)
    {
        if (store.ContainsKey(order.Id))
            throw new InvalidOperationException($"Order {order.Id} already exists.");
        store[order.Id] = order;
    }

    public void Update(Order order)
    {
        if (!store.ContainsKey(order.Id))
            throw new KeyNotFoundException($"Order {order.Id} not found.");
        store[order.Id] = order;
    }

    public void Remove(Guid id) => store.Remove(id);

    public IReadOnlyList<Order> GetByCustomer(Guid customerId) =>
        store.Values.Where(o => o.CustomerId == customerId).OrderBy(o => o.CreatedAt).ToList();
}
