namespace OrderService.Application.Abstractions;

// A small DTO used for background stock deduction.
public sealed record StockReservationItem(Guid ProductId, int Quantity);

// Background job payload.
public sealed record StockReservationWorkItem(Guid OrderId, IReadOnlyList<StockReservationItem> Items);

// Application layer abstraction: handler can enqueue a job without knowing *how* it runs.
public interface IStockReservationEnqueuer
{
    ValueTask EnqueueAsync(StockReservationWorkItem workItem, CancellationToken ct);
}