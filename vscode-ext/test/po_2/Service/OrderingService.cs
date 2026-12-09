using System;
using System.Linq;
using ECommerce.Domain.Events;
using ECommerce.Domain.Repositories;

namespace ECommerce.Domain.Services;

// Coordinates the use cases: loads aggregates through repositories, applies the domain
// services / aggregate behaviour, saves, then publishes the collected domain events.
// Dependencies come in through the primary constructor, so the service keeps no state.
public class OrderingService(
    ICustomerRepository customers,
    IProductRepository products,
    ICartRepository carts,
    IOrderRepository orders,
    IInvoiceRepository invoices,
    CheckoutService checkoutService,
    PaymentService paymentService,
    IDomainEventPublisher publisher)
{
    public Cart AddToCart(Guid customerId, Guid productId, int quantity)
    {
        _ = customers.GetById(customerId) ?? throw new InvalidOperationException($"Customer {customerId} not found.");
        var product = products.GetById(productId)
                      ?? throw new InvalidOperationException($"Product {productId} not found.");

        var cart = carts.GetByCustomer(customerId);
        if (cart is null)
        {
            cart = Factory.CreateCart(customerId);
            carts.Add(cart);
        }

        // check before changing the cart, so a rejected request leaves it untouched
        if (!product.IsInStock(cart.QuantityOf(productId) + quantity))
            throw new InvalidOperationException($"Only {product.Stock} of {product.Name} left in stock.");

        cart.AddProduct(productId, quantity);
        carts.Update(cart);
        publisher.PublishAll(cart.PullDomainEvents());
        return cart;
    }

    public Order PlaceOrder(Guid customerId)
    {
        var customer = customers.GetById(customerId)
                       ?? throw new InvalidOperationException($"Customer {customerId} not found.");
        var cart = carts.GetByCustomer(customerId)
                   ?? throw new InvalidOperationException("Customer has no cart.");

        var cartProducts = cart.Items.Keys
            .Select(products.GetById)
            .Where(p => p is not null)
            .Select(p => p!)
            .ToList();

        var order = checkoutService.Checkout(customer, cart, cartProducts, DateTime.UtcNow);

        foreach (var product in cartProducts)
            products.Update(product);
        orders.Add(order);
        publisher.PublishAll(order.PullDomainEvents());
        return order;
    }

    public Invoice PayOrder(Guid orderId, Money payment)
    {
        var order = orders.GetById(orderId)
                    ?? throw new InvalidOperationException($"Order {orderId} not found.");

        var invoice = paymentService.Pay(order, payment, DateTime.UtcNow);

        invoices.Add(invoice);
        orders.Update(order);
        publisher.PublishAll(order.PullDomainEvents());
        return invoice;
    }

    public void CancelOrder(Guid orderId, string reason)
    {
        var order = orders.GetById(orderId)
                    ?? throw new InvalidOperationException($"Order {orderId} not found.");

        order.Cancel(reason, DateTime.UtcNow);

        orders.Update(order);
        publisher.PublishAll(order.PullDomainEvents());
    }
}
