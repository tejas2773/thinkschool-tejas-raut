using Microsoft.EntityFrameworkCore;
using QuotesApi.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddJwtAuth(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();


app.MapAuthEndpoints();
app.MapQuoteEndpoints();
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();
    await db.Database.MigrateAsync();
    await TestUserSeeder.SeedAsync(db, app.Environment, app.Configuration);
}

app.MapGet("/", () => "Hello World!");
app.MapCollectionEndpoints();
app.Run();

public partial class Program { }
