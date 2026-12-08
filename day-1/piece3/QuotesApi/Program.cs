using Microsoft.EntityFrameworkCore;
using QuotesApi.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure();
builder.Services.AddSingleton<IClock, SystemClock>();

var app = builder.Build();
app.UseExceptionHandler();

app.MapQuoteEndpoints();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/", () => "Hello World!");
app.MapCollectionEndpoints();
app.Run();
