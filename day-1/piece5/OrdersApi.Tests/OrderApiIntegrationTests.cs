using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrdersApi;
using Xunit;

namespace OrdersApi.Tests;

public sealed class OrderApiIntegrationTests
{
    [Fact]
    public async Task PostsOneItemOrderAndReturnsCreatedWithOneLine()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new ProductEntity
        {
            Id = 1,
            Name = "Available item",
            Price = 12m,
            Weight = 1m,
            StockQuantity = 5,
            IsAvailable = true
        });
        await db.SaveChangesAsync();

        var request = new
        {
            customer = new { name = "Integration Customer", email = "integration@example.com" },
            items = new[] { new { productId = 1, quantity = 1, unitPrice = 1m } },
            sendConfirmation = false
        };
        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var responseJson = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(1, responseJson.RootElement.GetProperty("lineCount").GetInt32());
    }

    private sealed class OrdersApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<OrderDbContext>>();
                services.RemoveAll<DbContextOptions<OrderDbContext>>();
                services.RemoveAll<OrderDbContext>();

                var connection = new SqliteConnection("Data Source=:memory:");
                connection.Open();
                services.AddSingleton(connection);
                services.AddDbContext<OrderDbContext>(options => options.UseSqlite(connection));
            });
        }
    }

    // Test: validation rejects orders with negative quantity
    [Fact]
    public async Task RejectsOrderWithNegativeQuantity()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new ProductEntity
        {
            Id = 1,
            Name = "Available item",
            Price = 12m,
            Weight = 1m,
            StockQuantity = 5,
            IsAvailable = true
        });
        await db.SaveChangesAsync();

        var request = new
        {
            customer = new { name = "Integration Customer", email = "integration@example.com" },
            items = new[] { new { productId = 1, quantity = -1, unitPrice = 1m } },
            sendConfirmation = false
        };
        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Test: validation rejects orders with zero quantity
    [Fact]
    public async Task RejectsOrderWithZeroQuantity()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new ProductEntity
        {
            Id = 1,
            Name = "Available item",
            Price = 12m,
            Weight = 1m,
            StockQuantity = 5,
            IsAvailable = true
        });
        await db.SaveChangesAsync();

        var request = new
        {
            customer = new { name = "Integration Customer", email = "integration@example.com" },
            items = new[] { new { productId = 1, quantity = 0, unitPrice = 1m } },
            sendConfirmation = false
        };
        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // Test: validation rejects orders with quantity greater than 200
    [Fact]
    public async Task RejectsOrderWithQuantityGreaterThan200()
    {
        using var factory = new OrdersApiFactory();
        using var client = factory.CreateClient();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.Products.Add(new ProductEntity
        {
            Id = 1,
            Name = "Available item",
            Price = 12m,
            Weight = 1m,
            StockQuantity = 5,
            IsAvailable = true
        });
        await db.SaveChangesAsync();

        var request = new
        {
            customer = new { name = "Integration Customer", email = "integration@example.com" },
            items = new[] { new { productId = 1, quantity = 201, unitPrice = 1m } },
            sendConfirmation = false
        };
        using var response = await client.PostAsJsonAsync("/api/orders", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

}
