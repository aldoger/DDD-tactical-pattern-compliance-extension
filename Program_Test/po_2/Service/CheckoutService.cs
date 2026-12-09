using System;
using System.Collections.Generic;
using System.Linq;

namespace ECommerce.Domain.Services;

// Domain service: turning a cart into an order involves Customer, Cart and several Products,
// so the rule does not belong to any single aggregate. Stateless.
public class CheckoutService
{
    public Order Checkout(Customer customer, Cart cart, IReadOnlyCollection<Product> products, DateTime now)
    {
        if (customer is null) throw new ArgumentNullException(nameof(customer));
        if (cart is null) throw new ArgumentNullException(nameof(cart));
        if (products is null) throw new ArgumentNullException(nameof(products));

        if (cart.CustomerId != customer.Id)
            throw new InvalidOperationException("The cart does not belong to this customer.");
        if (cart.IsEmpty())
            throw new InvalidOperationException("Cannot check out an empty cart.");

        var items = new List<(Product Product, int Quantity)>();
        foreach (var (productId, quantity) in cart.Items)
        {
            var product = products.FirstOrDefault(p => p.Id == productId)
                          ?? throw new InvalidOperationException($"Product {productId} is no longer available.");

            product.DecreaseStock(quantity);
            items.Add((product, quantity));
        }

        return Factory.CreateOrder(customer, items, now);
    }
}
