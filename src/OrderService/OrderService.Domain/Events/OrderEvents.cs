using OrderService.Domain.Common;

namespace OrderService.Domain.Events;

public  record OrderCreatedEvent(Guid OrderId, string CustomerId) : DomainEvent(DateTimeOffset.UtcNow);



public  record OrderStatusChangedEvent(Guid OrderId, string CustomerId, int NewStatus) : DomainEvent(DateTimeOffset.UtcNow);
