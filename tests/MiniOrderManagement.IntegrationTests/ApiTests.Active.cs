using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniOrderManagement.Application;
using MiniOrderManagement.Infrastructure;
using Testcontainers.PostgreSql;

namespace MiniOrderManagement.IntegrationTests.Active;

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer database = new PostgreSqlBuilder()
        .WithImage("postgres:17-alpine")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder b) =>
        b.UseSetting("ConnectionStrings:Database", database.GetConnectionString());

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        using var scope = Services.CreateScope();
        await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Database.EnsureCreatedAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
    }
}

public sealed class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task CreateCancel_RestoresStockOnlyOnce()
    {
        var p = await (
            await client.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Keyboard", $"SKU-{Guid.NewGuid():N}"[..20], 100m, 5)
            )
        ).Content.ReadFromJsonAsync<ProductResponse>();
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest("Ada", "ada@example.com", [new(p!.Id, 2)])
        );
        Assert.True(
            response.StatusCode == HttpStatusCode.Created,
            await response.Content.ReadAsStringAsync()
        );
        var order = await response.Content.ReadFromJsonAsync<CreateOrderResponse>(Json);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await client.PostAsync($"/api/orders/{order!.Id}/cancel", null)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Conflict,
            (await client.PostAsync($"/api/orders/{order.Id}/cancel", null)).StatusCode
        );
        Assert.Equal(
            5,
            (await client.GetFromJsonAsync<ProductResponse>($"/api/products/{p.Id}"))!.StockQuantity
        );
    }

    [Fact]
    public async Task InsufficientStock_RollsBack()
    {
        var p = await (
            await client.PostAsJsonAsync(
                "/api/products",
                new CreateProductRequest("Low", $"LOW-{Guid.NewGuid():N}"[..20], 10m, 1)
            )
        ).Content.ReadFromJsonAsync<ProductResponse>();
        var response = await client.PostAsJsonAsync(
            "/api/orders",
            new CreateOrderRequest("Ada", "ada@example.com", [new(p!.Id, 2)])
        );
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            1,
            (await client.GetFromJsonAsync<ProductResponse>($"/api/products/{p.Id}"))!.StockQuantity
        );
    }
}
