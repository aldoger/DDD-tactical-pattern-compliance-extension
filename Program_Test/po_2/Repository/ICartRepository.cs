using System;
using System.Collections.Generic;

namespace ECommerce.Domain.Repositories;

public interface ICartRepository
{
    Cart? GetById(Guid id);
    IReadOnlyList<Cart> GetAll();
    void Add(Cart cart);
    void Update(Cart cart);
    void Remove(Guid id);
    Cart? GetByCustomer(Guid customerId);
}
