using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Orders.Application;
using Orders.Infrastructure;
using Xunit;

namespace Orders.Tests;

public class OrderServiceTests
{
    [Fact]
    public void CreateOrder_IsIdempotent_AndEmitsSingleOutboxEvent()
    {
        var store = new InMemoryOrderOutboxStore();
        var service = new OrderService(store);
        var request = new CreateOrderRequest(
            "cust-101",
            "inr",
            [new OrderItemRequest("SKU-1", "Coffee Beans", 2, 350m), new OrderItemRequest("SKU-2", "Mug", 1, 200m)]);

        var first = service.CreateOrder("idem-key-1", request);
        var second = service.CreateOrder("idem-key-1", request);

        Assert.False(first.IsReplay);
        Assert.True(second.IsReplay);
        Assert.Equal(first.Order.Id, second.Order.Id);
        Assert.Equal("INR", first.Order.Currency);
        Assert.Equal(900m, first.Order.TotalAmount);
        Assert.Single(store.GetAllMessages());
    }

    [Fact]
    public void CreateOrder_ThrowsValidation_ForMissingIdempotencyKey()
    {
        var service = new OrderService(new InMemoryOrderOutboxStore());
        var request = new CreateOrderRequest("cust-1", "USD", [new OrderItemRequest("A", "Item", 1, 10m)]);

        Assert.Throws<OrderValidationException>(() => service.CreateOrder(" ", request));
    }

    [Fact]
    public void CreateOrder_ThrowsValidation_ForNonPositiveQuantity()
    {
        var service = new OrderService(new InMemoryOrderOutboxStore());
        var request = new CreateOrderRequest("cust-1", "USD", [new OrderItemRequest("A", "Item", 0, 10m)]);

        Assert.Throws<OrderValidationException>(() => service.CreateOrder("idem-2", request));
    }
}

public class OrdersApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public OrdersApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var res = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task SwaggerEndpoint_ReturnsOrderPaths()
    {
        using var response = await _client.GetAsync("/swagger/v1/swagger.json");
        response.EnsureSuccessStatusCode();

        using var document = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/api/orders", out _));
    }

    [Fact]
    public async Task CreateOrder_ReturnsBadRequest_WhenIdempotencyKeyMissing()
    {
        var request = new CreateOrderRequest("cust-1", "USD", [new OrderItemRequest("SKU-1", "Book", 1, 15m)]);
        var res = await _client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_ReturnsCreatedThenOk_WithSameOrderId_OnRetry()
    {
        var request = new CreateOrderRequest("cust-99", "USD", [new OrderItemRequest("SKU-9", "Keyboard", 1, 75m)]);

        using var req1 = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(request) };
        req1.Headers.Add("Idempotency-Key", "http-idem-99");
        var res1 = await _client.SendAsync(req1);

        using var req2 = new HttpRequestMessage(HttpMethod.Post, "/api/orders") { Content = JsonContent.Create(request) };
        req2.Headers.Add("Idempotency-Key", "http-idem-99");
        var res2 = await _client.SendAsync(req2);

        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, res2.StatusCode);

        var order1 = await res1.Content.ReadFromJsonAsync<OrderResponse>();
        var order2 = await res2.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal(order1!.Id, order2!.Id);
    }
}
