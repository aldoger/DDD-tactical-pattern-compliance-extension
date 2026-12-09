using System;
using System.Collections.Generic;

namespace ECommerce.Domain.Repositories;

public interface ICustomerRepository
{
    Customer? GetById(Guid id);
    IReadOnlyList<Customer> GetAll();
    void Add(Customer customer);
    void Update(Customer customer);
    void Remove(Guid id);
}
