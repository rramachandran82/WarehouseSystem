namespace OrderService.Domain.Entities;

public  class OrderItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }

    private OrderItem() {}

    public OrderItem(Guid productId, int quantity)
    {
        if (productId == Guid.Empty) throw new ArgumentException("ProductId is required.", nameof(productId));



        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be > 0.");
        ProductId = productId;
        Quantity = quantity;
    }
}
