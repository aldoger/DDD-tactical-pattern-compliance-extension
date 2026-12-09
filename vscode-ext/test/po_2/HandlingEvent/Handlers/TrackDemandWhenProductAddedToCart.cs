using System;
using ECommerce.Domain.Repositories;

namespace ECommerce.Domain.Events.Handlers;

// Subscriber of ProductAddToCart: records customer demand on the product.
public class TrackDemandWhenProductAddedToCart(IProductRepository products) : IDomainEventHandler<ProductAddToCart>
{
    public void Handle(ProductAddToCart domainEvent)
    {
        var product = products.GetById(domainEvent.ProductId)
                      ?? throw new InvalidOperationException($"Product {domainEvent.ProductId} not found.");

        product.RecordAddedToCart(domainEvent.Quantity, domainEvent.OccurredOn);
        products.Update(product);
    }
}
