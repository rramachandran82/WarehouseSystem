using InventoryService.Domain.Common;

namespace InventoryService.Domain.Events;

public  record ProductCreatedEvent(Guid ProductId) : DomainEvent(DateTimeOffset.UtcNow);



public  record ProductUpdatedEvent(Guid ProductId) : DomainEvent(DateTimeOffset.UtcNow);
