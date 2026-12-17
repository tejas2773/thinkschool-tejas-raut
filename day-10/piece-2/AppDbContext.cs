using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

public class AppDbContext : DbContext
{
    public DbSet<Quote> Quotes => Set<Quote>();

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("DAY10_DB_CONNECTION")
            ?? throw new InvalidOperationException(
                "Database connection string is missing.");

        optionsBuilder.UseSqlServer(connectionString);

        if (Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") == "Development")
            {
                optionsBuilder
                    .LogTo(Console.WriteLine, LogLevel.Information)
                    .EnableSensitiveDataLogging();
            }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Quote>()
            .ToTable("QuotesIndexDemo", "dbo");

        modelBuilder.Entity<Quote>()
            .HasKey(q => q.Id);
    }
}