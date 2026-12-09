using System;

namespace ECommerce.Domain;

// Entity / aggregate root of the Product aggregate (Money is its value object part).
public class Product
{
    public Guid Id { get; }
    public string Name { get; private set; }
    public Money Price { get; private set; }
    public int Stock { get; private set; }
    public int UnitsAddedToCarts { get; private set; }
    public DateTime? LastAddedToCartAt { get; private set; }

    public Product(Guid id, string name, Money price, int stock)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Product id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        if (stock < 0)
            throw new ArgumentOutOfRangeException(nameof(stock));

        Id = id;
        Name = name.Trim();
        Price = price ?? throw new ArgumentNullException(nameof(price));
        Stock = stock;
    }

    public bool IsInStock(int quantity) => quantity > 0 && Stock >= quantity;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.", nameof(name));
        Name = name.Trim();
    }

    public void ChangePrice(Money newPrice)
    {
        if (newPrice is null) throw new ArgumentNullException(nameof(newPrice));
        if (newPrice.Currency != Price.Currency)
            throw new InvalidOperationException("Price currency cannot change.");
        Price = newPrice;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Stock += quantity;
    }

    public void RecordAddedToCart(int quantity, DateTime addedAt)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        UnitsAddedToCarts += quantity;
        LastAddedToCartAt = addedAt;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (!IsInStock(quantity))
            throw new InvalidOperationException($"Not enough stock for {Name}.");
        Stock -= quantity;
    }
}
