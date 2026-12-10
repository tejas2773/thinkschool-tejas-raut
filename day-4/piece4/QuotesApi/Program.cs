using Microsoft.EntityFrameworkCore;
using QuotesApi.Services;
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

// Serilog is registered per host (not via the static Log.Logger), so every
// WebApplicationFactory in the tests gets its own logger.
builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [CorrelationId: {CorrelationId}] {SourceContext}: {Message:lj}{NewLine}{Exception}"));

builder.Services.AddInfrastructure();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddJwtAuth(builder.Configuration);

var app = builder.Build();

// Attach HttpContext.TraceIdentifier as CorrelationId to every log written during the request.
// ("TraceId" is reserved by Serilog for the Activity trace id, so a distinct name is used.)
app.Use(async (context, next) =>
{
    using (LogContext.PushProperty("CorrelationId", context.TraceIdentifier))
    {
        await next(context);
    }
});
app.UseSerilogRequestLogging();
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
