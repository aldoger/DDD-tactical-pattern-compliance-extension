using System;
using System.Collections.Generic;

namespace ECommerce.Domain.Repositories;

public interface IProductRepository
{
    Product? GetById(Guid id);
    IReadOnlyList<Product> GetAll();
    void Add(Product product);
    void Update(Product product);
    void Remove(Guid id);
}
