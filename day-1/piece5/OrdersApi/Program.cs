using Microsoft.EntityFrameworkCore;
using OrdersApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Orders") ?? "Data Source=orders.db"));
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddSingleton<IShippingStrategy, StandardShippingStrategy>();
builder.Services.AddSingleton<IShippingStrategy, ExpressShippingStrategy>();
builder.Services.AddSingleton<ShippingCalculator>();

var app = builder.Build();

app.MapGet("/", () => "Hello World!");
app.MapOrderController();

app.Run();

public partial class Program
{
}
