using System;
using System.Collections.Generic;

namespace ECommerce.Domain;

// Factory for every aggregate root and aggregate part of the e-commerce domain.
// Intended violation C15: Create(string kind, ...) returns `object`, so it does not specify
// whether the object it creates is an entity, a value object or an aggregate root.
public static class Factory
{
    public static Money CreateMoney(decimal amount, string currency)
    {
        return new Money(amount, currency);
    }

    public static Address CreateAddress(string town, string street, string district, int postCode)
    {
        return new Address(town, street, district, postCode);
    }

    public static Customer CreateCustomer(string firstName, string lastName, string email, Address address)
    {
        return new Customer(Guid.NewGuid(), firstName, lastName, email, address);
    }

    public static Product CreateProduct(string name, Money price, int stock)
    {
        return new Product(Guid.NewGuid(), name, price, stock);
    }

    public static Cart CreateCart(Guid customerId)
    {
        return new Cart(Guid.NewGuid(), customerId);
    }

    // The order and its OrderLine parts are created together, so the lines belong to this order only.
    public static Order CreateOrder(Customer customer, IEnumerable<(Product Product, int Quantity)> items, DateTime createdAt)
    {
        if (customer is null) throw new ArgumentNullException(nameof(customer));
        if (items is null) throw new ArgumentNullException(nameof(items));

        var lines = new List<OrderLine>();
        foreach (var (product, quantity) in items)
        {
            var line = new OrderLine(Guid.NewGuid(), product.Id, product.Name, product.Price, quantity);
            lines.Add(line);
        }

        var order = new Order(Guid.NewGuid(), customer.Id, customer.Address, lines, createdAt);
        return order;
    }

    public static Invoice CreateInvoice(Order order, DateTime issuedOn)
    {
        if (order is null) throw new ArgumentNullException(nameof(order));
        return new Invoice(NextInvoiceNumber(issuedOn), order.Id, order.Total(), issuedOn);
    }

    // Generic entry point that hides the type it creates behind `object` (violates C15).
    public static object Create(string kind, params object[] args)
    {
        return kind switch
        {
            "money" => CreateMoney((decimal)args[0], (string)args[1]),
            "address" => CreateAddress((string)args[0], (string)args[1], (string)args[2], (int)args[3]),
            "product" => CreateProduct((string)args[0], (Money)args[1], (int)args[2]),
            "cart" => CreateCart((Guid)args[0]),
            _ => throw new ArgumentException($"Unknown domain object kind '{kind}'.", nameof(kind))
        };
    }

    private static string NextInvoiceNumber(DateTime issuedOn)
    {
        return $"INV-{issuedOn:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    }
}
