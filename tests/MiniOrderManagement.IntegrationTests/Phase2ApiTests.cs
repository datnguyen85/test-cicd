using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Domain.Orders;
using MiniOrderManagement.Domain.Payments;

namespace MiniOrderManagement.IntegrationTests.Active;

public sealed class Phase2ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
    private readonly HttpClient client = factory.CreateClient();

    [Theory]
    [InlineData(PaymentMethod.CashOnDelivery)]
    [InlineData(PaymentMethod.BankTransfer)]
    [InlineData(PaymentMethod.EWallet)]
    public async Task PayOrder_UsesRequestedStrategyAndMarksOrderPaid(PaymentMethod method)
    {
        var order = await CreateOrderAsync();

        var response = await client.PostAsJsonAsync(
            $"/api/orders/{order.Id}/payments",
            new PayOrderRequest(method),
            Json
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payment = await response.Content.ReadFromJsonAsync<PaymentResponse>(Json);
        Assert.Equal(method, payment!.Method);
        Assert.Equal(PaymentStatus.Completed, payment.Status);
        Assert.Equal(order.TotalAmount, payment.Amount);

        var savedOrder = await client.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/{order.Id}",
            Json
        );
        Assert.Equal(OrderStatus.Paid, savedOrder!.Status);
    }

    [Fact]
    public async Task PayOrderTwice_ReturnsConflict()
    {
        var order = await CreateOrderAsync();
        var request = new PayOrderRequest(PaymentMethod.EWallet);
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await client.PostAsJsonAsync($"/api/orders/{order.Id}/payments", request, Json)
            ).StatusCode
        );

        var duplicate = await client.PostAsJsonAsync(
            $"/api/orders/{order.Id}/payments",
            request,
            Json
        );
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task InvalidCreateOrder_IsRejectedByValidationPipeline()
    {
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest("", "not-an-email", []),
            Json
        );
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public void OrderCodeGenerator_IsSingleton()
    {
        using var scope = factory.Services.CreateScope();
        var first = scope.ServiceProvider.GetRequiredService<IOrderCodeGenerator>();
        var second = scope.ServiceProvider.GetRequiredService<IOrderCodeGenerator>();
        Assert.Same(first, second);
    }

    private async Task<CreateOrderResponse> CreateOrderAsync()
    {
        var product = await (
            await client.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest(
                    "Phase 2 product",
                    $"P2-{Guid.NewGuid():N}"[..20],
                    42.50m,
                    10
                )
            )
        ).Content.ReadFromJsonAsync<ProductResponse>();
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest(
                "Ada",
                "ada@example.com",
                [new CreateOrderItemRequest(product!.Id, 2)]
            ),
            Json
        );
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateOrderResponse>(Json))!;
    }
}
