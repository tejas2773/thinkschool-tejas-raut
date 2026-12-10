using Microsoft.EntityFrameworkCore;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<QuotesDbContext>(options =>
            options.UseSqlite(
            Environment.GetEnvironmentVariable("QUOTES_DB_CONNECTION")
            ?? "Data Source=quotes.db"));
        services.AddScoped<IQuoteRepository, QuoteRepository>();
        services.AddTransient<QuoteService>();
        services.AddTransient<CollectionService>();
        services.AddScoped<ICollectionRepository, CollectionRepository>();
        services.AddProblemDetails();
        return services;
    }
}