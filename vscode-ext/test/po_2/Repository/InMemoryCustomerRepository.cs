using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Repositories;

// The backing store is injected through the primary constructor, so the repository keeps no attributes.
public class InMemoryCustomerRepository(IDictionary<Guid, Customer> store) : ICustomerRepository
{
    public Customer? GetById(Guid id) => store.TryGetValue(id, out var customer) ? customer : null;

    public IReadOnlyList<Customer> GetAll() => store.Values.ToList();

    public void Add(Customer customer)
    {
        if (store.ContainsKey(customer.Id))
            throw new InvalidOperationException($"Customer {customer.Id} already exists.");
        store[customer.Id] = customer;
    }

    public void Update(Customer customer)
    {
        if (!store.ContainsKey(customer.Id))
            throw new KeyNotFoundException($"Customer {customer.Id} not found.");
        store[customer.Id] = customer;
    }

    public void Remove(Guid id) => store.Remove(id);
}
