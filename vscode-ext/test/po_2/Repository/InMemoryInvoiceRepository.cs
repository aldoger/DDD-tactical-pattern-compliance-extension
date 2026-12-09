using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Repositories;

// Keyed by invoice number because Invoice has no identity of its own.
public class InMemoryInvoiceRepository(IDictionary<string, Invoice> store) : IInvoiceRepository
{
    public Invoice? GetByNumber(string number) => store.TryGetValue(number, out var invoice) ? invoice : null;

    public Invoice? GetByOrder(Guid orderReference) =>
        store.Values.FirstOrDefault(i => i.OrderReference == orderReference);

    public IReadOnlyList<Invoice> GetAll() => store.Values.ToList();

    public void Add(Invoice invoice)
    {
        if (store.ContainsKey(invoice.Number))
            throw new InvalidOperationException($"Invoice {invoice.Number} already exists.");
        store[invoice.Number] = invoice;
    }

    public void Update(Invoice invoice)
    {
        if (!store.ContainsKey(invoice.Number))
            throw new KeyNotFoundException($"Invoice {invoice.Number} not found.");
        store[invoice.Number] = invoice;
    }

    public void Remove(string number) => store.Remove(number);
}
