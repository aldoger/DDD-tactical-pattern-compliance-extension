using System;
using System.Collections.Generic;

namespace ECommerce.Domain.Repositories;

// Invoice has no identity, so it is looked up by its number or by the order it belongs to.
public interface IInvoiceRepository
{
    Invoice? GetByNumber(string number);
    Invoice? GetByOrder(Guid orderReference);
    IReadOnlyList<Invoice> GetAll();
    void Add(Invoice invoice);
    void Update(Invoice invoice);
    void Remove(string number);
}
