using Microsoft.AspNetCore.Mvc;
using Orders.Application;
using Orders.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

builder.Services.AddSingleton<InMemoryOrderOutboxStore>();
builder.Services.AddSingleton<IOrderStore>(sp => sp.GetRequiredService<InMemoryOrderOutboxStore>());
builder.Services.AddSingleton<IOutboxReader>(sp => sp.GetRequiredService<InMemoryOrderOutboxStore>());
builder.Services.AddSingleton<OrderService>();
builder.Services.AddHostedService<OutboxDispatcherService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

app.MapHealthChecks("/health");

app.MapGet("/api/orders", (OrderService service) => Results.Ok(service.GetAll()))
    .WithName("ListOrders");

app.MapGet("/api/orders/{id:guid}", (Guid id, OrderService service) =>
{
    var order = service.GetById(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
}).WithName("GetOrder");

app.MapPost("/api/orders", (
    [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
    [FromBody] CreateOrderRequest request,
    OrderService service) =>
{
    try
    {
        var result = service.CreateOrder(idempotencyKey ?? string.Empty, request);
        return result.IsReplay
            ? Results.Ok(result.Order)
            : Results.Created($"/api/orders/{result.Order.Id}", result.Order);
    }
    catch (OrderValidationException ex)
    {
        return Results.Problem(
            title: "Invalid order request",
            detail: ex.Message,
            statusCode: StatusCodes.Status400BadRequest);
    }
}).WithName("CreateOrder");

app.MapGet("/api/outbox", (IOutboxReader outbox) => Results.Ok(outbox.GetAllMessages()))
    .WithName("ListOutboxMessages");

app.Run();

public partial class Program { }
