using System.ComponentModel.DataAnnotations.Schema;

namespace OrderService.Domain.Common;
/*
 * Base class supports domain events list. 	[NotMapped] ensures EF doesn’t try to persist domain events.


 * */
public abstract class EntityBase : IHasDomainEvents
{
    [NotMapped]
    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private readonly List<DomainEvent> _domainEvents = new();
    
    protected void Raise(DomainEvent @event) => _domainEvents.Add(@event);




    public void ClearDomainEvents() => _domainEvents.Clear();
}
