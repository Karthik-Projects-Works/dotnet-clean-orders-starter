using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orders.Application;
using Orders.Domain;

namespace Orders.Infrastructure;

/// <summary>
/// Thread-safe in-memory reference store that commits an Order and its OutboxMessage
/// atomically under a single lock. Swap with EF Core + SQL Server/PostgreSQL transaction in production.
/// </summary>
public sealed class InMemoryOrderOutboxStore : IOrderStore, IOutboxReader
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Order> _ordersById = new();
    private readonly Dictionary<string, Order> _ordersByKey = new(StringComparer.Ordinal);
    private readonly List<OutboxMessage> _outbox = new();

    public Order? GetById(Guid id)
    {
        lock (_gate)
            return _ordersById.GetValueOrDefault(id);
    }

    public Order? GetByIdempotencyKey(string idempotencyKey)
    {
        lock (_gate)
            return _ordersByKey.GetValueOrDefault(idempotencyKey);
    }

    public IReadOnlyList<Order> GetAll()
    {
        lock (_gate)
            return _ordersById.Values.OrderByDescending(o => o.CreatedAtUtc).ToList();
    }

    public bool TryAddWithOutbox(Order order, OutboxMessage outboxMessage, out Order existingOrder)
    {
        lock (_gate)
        {
            if (_ordersByKey.TryGetValue(order.IdempotencyKey, out var found))
            {
                existingOrder = found;
                return false;
            }

            _ordersById[order.Id] = order;
            _ordersByKey[order.IdempotencyKey] = order;
            _outbox.Add(outboxMessage);
            existingOrder = order;
            return true;
        }
    }

    public IReadOnlyList<OutboxMessage> GetAllMessages()
    {
        lock (_gate)
            return _outbox.OrderByDescending(m => m.OccurredAtUtc).ToList();
    }

    public IReadOnlyList<OutboxMessage> GetPending(int maxCount)
    {
        lock (_gate)
            return _outbox.Where(m => !m.IsDispatched).Take(maxCount).ToList();
    }
}

/// <summary>
/// Background worker that dispatches pending outbox messages cleanly (swap log sink for RabbitMQ / Service Bus / Kafka).
/// </summary>
public sealed class OutboxDispatcherService(
    IOutboxReader outboxReader,
    ILogger<OutboxDispatcherService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var pending = outboxReader.GetPending(25);
            foreach (var message in pending)
            {
                try
                {
                    logger.LogInformation("Dispatching outbox event {EventType} ({MessageId})", message.EventType, message.Id);
                    message.MarkDispatched(DateTimeOffset.UtcNow);
                }
                catch (Exception ex)
                {
                    message.MarkFailed(ex.Message);
                    logger.LogError(ex, "Failed dispatching outbox event {MessageId}", message.Id);
                }
            }
        }
    }
}
