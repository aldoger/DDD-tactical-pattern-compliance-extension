using System;
using System.Collections.Generic;

namespace ECommerce.Domain.Repositories;

public interface IOrderRepository
{
    Order? GetById(Guid id);
    IReadOnlyList<Order> GetAll();
    void Add(Order order);
    void Update(Order order);
    void Remove(Guid id);
    IReadOnlyList<Order> GetByCustomer(Guid customerId);
}
