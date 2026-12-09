using System;
using ECommerce.Domain.Repositories;

namespace ECommerce.Domain.Events.Handlers;

// Subscriber of OrderCancelled: stock reserved by the order goes back to the products.
public class RestockWhenOrderCancelled(IOrderRepository orders, IProductRepository products)
    : IDomainEventHandler<OrderCancelled>
{
    public void Handle(OrderCancelled domainEvent)
    {
        var order = orders.GetById(domainEvent.OrderId)
                    ?? throw new InvalidOperationException($"Order {domainEvent.OrderId} not found.");

        foreach (var line in order.Lines)
        {
            var product = products.GetById(line.ProductId);
            if (product is null) continue;

            product.IncreaseStock(line.Quantity);
            products.Update(product);
        }
    }
}
