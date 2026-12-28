namespace Orders.Domain;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Cancelled
}

public sealed record OrderItem(string Sku, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string CustomerId { get; init; }
    public required string IdempotencyKey { get; init; }
    public required string Currency { get; init; }
    public required IReadOnlyList<OrderItem> Items { get; init; }
    public decimal TotalAmount { get; init; }
    public OrderStatus Status { get; private set; } = OrderStatus.Confirmed;
    public DateTimeOffset CreatedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    public void Cancel() => Status = OrderStatus.Cancelled;
}

public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string EventType { get; init; }
    public required string PayloadJson { get; init; }
    public DateTimeOffset OccurredAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? DispatchedAtUtc { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    public bool IsDispatched => DispatchedAtUtc.HasValue;

    public void MarkDispatched(DateTimeOffset utcNow)
    {
        DispatchedAtUtc = utcNow;
        LastError = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        LastError = error;
    }
}
