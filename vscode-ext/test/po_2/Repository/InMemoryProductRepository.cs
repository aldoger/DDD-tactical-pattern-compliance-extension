using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Repositories;

// The backing store is injected through the primary constructor, so the repository keeps no attributes.
public class InMemoryProductRepository(IDictionary<Guid, Product> store) : IProductRepository
{
    public Product? GetById(Guid id) => store.TryGetValue(id, out var product) ? product : null;

    public IReadOnlyList<Product> GetAll() => store.Values.ToList();

    public void Add(Product product)
    {
        if (store.ContainsKey(product.Id))
            throw new InvalidOperationException($"Product {product.Id} already exists.");
        store[product.Id] = product;
    }

    public void Update(Product product)
    {
        if (!store.ContainsKey(product.Id))
            throw new KeyNotFoundException($"Product {product.Id} not found.");
        store[product.Id] = product;
    }

    public void Remove(Guid id) => store.Remove(id);
}
