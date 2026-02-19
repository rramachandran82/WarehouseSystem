using OrderService.Domain.Common;
using OrderService.Domain.Events;

namespace OrderService.Domain.Entities;
/*
Status transitions enforced:
	Canceled cannot transition
	Shipped cannot go backward
	Must be Processed before Shipped

 */
public  class Order : EntityBase
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string CustomerId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;




    public long Version { get; private set; } = 0;

    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items;

    private Order() { }

    public Order(Guid id, string customerId, IEnumerable<OrderItem> items)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(customerId)) throw new ArgumentException("CustomerId is required.", nameof(customerId));
        CustomerId = customerId.Trim();

        var list = items?.ToList() ?? [];
        if (list.Count == 0) throw new InvalidOperationException("Orders must contain at least one item.");




        Id = id;
        _items.AddRange(list);

        IncrementVersion();
        Raise(new OrderCreatedEvent(Id, CustomerId));
    }
    //SetStatus(OrderStatus status) ->  enforces transition rules + raises event
    public void SetStatus(OrderStatus status)
    {
        if (status == Status) return;

        if (Status == OrderStatus.Canceled)
            throw new InvalidOperationException("Canceled orders cannot transition to another status.");




        if (Status == OrderStatus.Shipped && status != OrderStatus.Shipped)
            throw new InvalidOperationException("Shipped orders cannot transition backwards.");




        if (status == OrderStatus.Shipped && Status != OrderStatus.Processed)
            throw new InvalidOperationException("Order must be Processed before it can be Shipped.");


        Status = status;
        IncrementVersion();
        Raise(new OrderStatusChangedEvent(Id, CustomerId, (int)Status));
    }

    private void IncrementVersion() => Version = checked(Version + 1);


    public void ReplaceItems(IEnumerable<OrderItem> newItems)
    {
        if (newItems is null) throw new ArgumentNullException(nameof(newItems));

        var itemsList = newItems.ToList();
        if (itemsList.Count == 0)
            throw new InvalidOperationException("Order must contain at least one item.");

        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Only Pending orders can be updated.");

        // Replace items
        _items.Clear();
        foreach (var item in itemsList)
            _items.Add(item);
    }
}
