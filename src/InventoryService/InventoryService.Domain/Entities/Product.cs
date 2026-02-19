using InventoryService.Domain.Common;
using InventoryService.Domain.Events;

namespace InventoryService.Domain.Entities;

public  class Product : EntityBase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }

 
    public int Quantity { get; set; }


    public long Version { get; set; } = 0;

    private Product() { }

    public Product(string name, string category, decimal price, int quantity)
    {
        UpdateCore(name, category, price);
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Quantity = quantity;
        VersionIncrement();
        Raise(new ProductCreatedEvent(Id));
    }

    public void Update(string name, string category, decimal price)
    {



        UpdateCore(name, category, price);
        VersionIncrement();


        Raise(new ProductUpdatedEvent(Id));
    }

    private void UpdateCore(string name, string category, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));


        if (string.IsNullOrWhiteSpace(category)) throw new ArgumentException("Category is required.", nameof(category));


        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price), "Price cannot be negative.");

        Name = name.Trim();
        Category = category.Trim();
        Price = price;
    }

    public void AdjustQuantity(int AdjustedStockQuantityChange)
    {
        var newQty = checked(Quantity + AdjustedStockQuantityChange);


        if (newQty < 0) throw new InvalidOperationException("Quantity cannot fall below zero.");
        Quantity = newQty;


        VersionIncrement();
    }

    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be > 0.");



        if (Quantity < quantity) throw new InvalidOperationException("Insufficient inventory.");
        Quantity -= quantity;



        VersionIncrement();
    }

    private void VersionIncrement() => Version = checked(Version + 1);
}
