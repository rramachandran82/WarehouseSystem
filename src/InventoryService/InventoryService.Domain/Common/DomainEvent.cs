namespace InventoryService.Domain.Common;

public abstract record DomainEvent(DateTimeOffset OccurredAtUtc);

public interface IHasDomainEvents
{
    IReadOnlyCollection<DomainEvent> DomainEvents { get; }


    void ClearDomainEvents();
}
