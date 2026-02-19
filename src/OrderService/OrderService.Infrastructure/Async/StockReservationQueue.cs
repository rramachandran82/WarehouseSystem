using System.Threading.Channels;
using OrderService.Application.Abstractions;

namespace OrderService.Infrastructure.Async;

// Concrete queue implementation used by the background worker.
// Registered as Singleton.
public sealed class StockReservationQueue : IStockReservationEnqueuer
{
    private readonly Channel<StockReservationWorkItem> _channel =
        Channel.CreateUnbounded<StockReservationWorkItem>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            });

    internal ChannelReader<StockReservationWorkItem> Reader => _channel.Reader;

    public ValueTask EnqueueAsync(StockReservationWorkItem workItem, CancellationToken ct)
        => _channel.Writer.WriteAsync(workItem, ct);
}