using ECommerce.Domain.Repositories;

namespace ECommerce.Domain.Events.Handlers;

// Subscriber of OrderCreated: once the order exists, the customer's cart is emptied.
public class ClearCartWhenOrderCreated(ICartRepository carts) : IDomainEventHandler<OrderCreated>
{
    public void Handle(OrderCreated domainEvent)
    {
        var cart = carts.GetByCustomer(domainEvent.CustomerId);
        if (cart is null || cart.IsEmpty()) return;

        cart.RemoveAllProduct();
        carts.Update(cart);
    }
}
