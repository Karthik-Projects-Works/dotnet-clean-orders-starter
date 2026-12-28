using System.Text.Json;
using Orders.Domain;

namespace Orders.Application;

public sealed record OrderItemRequest(string Sku, string Name, int Quantity, decimal UnitPrice);
public sealed record CreateOrderRequest(string CustomerId, string Currency, IReadOnlyList<OrderItemRequest> Items);
public sealed record OrderResponse(Guid Id, string CustomerId, string Currency, decimal TotalAmount, string Status, DateTimeOffset CreatedAtUtc, IReadOnlyList<OrderItem> Items);
public sealed record CreateOrderResult(OrderResponse Order, bool IsReplay);

public interface IOrderStore
{
    Order? GetById(Guid id);
    Order? GetByIdempotencyKey(string idempotencyKey);
    IReadOnlyList<Order> GetAll();
    bool TryAddWithOutbox(Order order, OutboxMessage outboxMessage, out Order existingOrder);
}

public interface IOutboxReader
{
    IReadOnlyList<OutboxMessage> GetAllMessages();
    IReadOnlyList<OutboxMessage> GetPending(int maxCount);
}

public sealed class OrderValidationException(string message) : Exception(message);

public sealed class OrderService(IOrderStore store)
{
    public CreateOrderResult CreateOrder(string idempotencyKey, CreateOrderRequest request)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new OrderValidationException("Idempotency-Key header is required.");
        if (string.IsNullOrWhiteSpace(request.CustomerId))
            throw new OrderValidationException("CustomerId is required.");
        if (string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Trim().Length != 3)
            throw new OrderValidationException("Currency must be a 3-letter ISO code (e.g., INR, USD).");
        if (request.Items is null || request.Items.Count == 0)
            throw new OrderValidationException("At least one order item is required.");

        var normalizedKey = idempotencyKey.Trim();
        var existing = store.GetByIdempotencyKey(normalizedKey);
        if (existing is not null)
            return new CreateOrderResult(Map(existing), IsReplay: true);

        var items = new List<OrderItem>(request.Items.Count);
        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Sku) || string.IsNullOrWhiteSpace(item.Name))
                throw new OrderValidationException("Each item requires a SKU and name.");
            if (item.Quantity <= 0)
                throw new OrderValidationException($"Quantity for SKU '{item.Sku}' must be > 0.");
            if (item.UnitPrice <= 0)
                throw new OrderValidationException($"UnitPrice for SKU '{item.Sku}' must be > 0.");

            items.Add(new OrderItem(item.Sku.Trim(), item.Name.Trim(), item.Quantity, item.UnitPrice));
        }

        var currency = request.Currency.Trim().ToUpperInvariant();
        var total = items.Sum(i => i.LineTotal);

        var order = new Order
        {
            CustomerId = request.CustomerId.Trim(),
            IdempotencyKey = normalizedKey,
            Currency = currency,
            Items = items,
            TotalAmount = total
        };

        var outbox = new OutboxMessage
        {
            EventType = "order.created.v1",
            PayloadJson = JsonSerializer.Serialize(new
            {
                orderId = order.Id,
                customerId = order.CustomerId,
                currency = order.Currency,
                totalAmount = order.TotalAmount,
                createdAtUtc = order.CreatedAtUtc
            })
        };

        if (!store.TryAddWithOutbox(order, outbox, out var persisted))
            return new CreateOrderResult(Map(persisted), IsReplay: true);

        return new CreateOrderResult(Map(persisted), IsReplay: false);
    }

    public OrderResponse? GetById(Guid id)
    {
        var order = store.GetById(id);
        return order is null ? null : Map(order);
    }

    public IReadOnlyList<OrderResponse> GetAll() => store.GetAll().Select(Map).ToList();

    private static OrderResponse Map(Order o) =>
        new(o.Id, o.CustomerId, o.Currency, o.TotalAmount, o.Status.ToString(), o.CreatedAtUtc, o.Items);
}
