using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Messaging;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Payments;
using MiniOrderManagement.Infrastructure;

namespace MiniOrderManagement.IntegrationTests.Active;

public sealed class Phase3ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task CreateOrder_PersistsOrderAndOutbox_WhenRabbitMqIsUnavailable()
    {
        var product = await CreateProductAsync();
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                "Grace",
                "grace@example.com",
                [new CreateOrderItemRequest(product.Id, 1)]
            )
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<CreateOrderResponse>(Json);
        Assert.NotNull(order);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var messages = await db.OutboxMessages
            .Where(x => x.RoutingKey == MessagingTopology.OrderCreatedRoutingKey)
            .ToListAsync();
        var outbox = Assert.Single(messages, x =>
            JsonSerializer.Deserialize<OrderCreatedIntegrationEvent>(x.Payload, Json)?.OrderId == order.Id
        );

        Assert.Equal(MessagingTopology.OrderExchange, outbox.Exchange);
        Assert.Null(outbox.ProcessedAt);
        Assert.Equal(0, outbox.RetryCount);
    }

    [Fact]
    public async Task CancelAndPayment_EachPersistTheirIntegrationEvent()
    {
        var cancelledOrder = await CreateOrderAsync();
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PostAsync($"/api/orders/{cancelledOrder.Id}/cancel", null)).StatusCode
        );

        var paidOrder = await CreateOrderAsync();
        var paymentResponse = await client.PostAsJsonAsync(
            $"/api/orders/{paidOrder.Id}/payments",
            new PayOrderRequest(PaymentMethod.EWallet)
        );
        paymentResponse.EnsureSuccessStatusCode();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var messages = await db.OutboxMessages
            .Where(x => x.RoutingKey == MessagingTopology.OrderCancelledRoutingKey
                || x.RoutingKey == MessagingTopology.PaymentCompletedRoutingKey)
            .ToListAsync();
        Assert.Contains(messages, x =>
            x.RoutingKey == MessagingTopology.OrderCancelledRoutingKey
            && JsonSerializer.Deserialize<OrderCancelledIntegrationEvent>(x.Payload, Json)?.OrderId
                == cancelledOrder.Id
        );
        Assert.Contains(messages, x =>
            x.RoutingKey == MessagingTopology.PaymentCompletedRoutingKey
            && JsonSerializer.Deserialize<PaymentCompletedIntegrationEvent>(x.Payload, Json)?.OrderId
                == paidOrder.Id
        );
    }

    private async Task<ProductResponse> CreateProductAsync() =>
        (
            await (
                await client.PostAsJsonAsync(
                    "/api/products",
                    new CreateProductRequest(
                        "Phase 3 product",
                        $"P3-{Guid.NewGuid():N}"[..20],
                        25m,
                        10
                    )
                )
            ).Content.ReadFromJsonAsync<ProductResponse>()
        )!;

    private async Task<CreateOrderResponse> CreateOrderAsync()
    {
        var product = await CreateProductAsync();
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                "Grace",
                "grace@example.com",
                [new CreateOrderItemRequest(product.Id, 1)]
            )
        );
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateOrderResponse>(Json))!;
    }
}
