using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Quotes.Tests.Integration;

public sealed class MigrationIntegrationTests
{
    [Fact]
    public async Task Startup_AppliesAllMigrationsAndLeavesNonePending()
    {
        using var factory = new QuotesApiFactory();
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<QuotesDbContext>();

        var applied = await db.Database.GetAppliedMigrationsAsync();
        var pending = await db.Database.GetPendingMigrationsAsync();
        var expected = new[]
        {
            "20261207090218_InitialCreate",
            "20261208093525_AddCollections",
            "20261208142600_AddQuoteSoftDelete",
            "20261208180129_AddUsers",
            "20261209034830_AddRefreshTokens",
            "20261209140615_AddQuoteOwnerKey"
        };

        Assert.Equal(expected, applied);
        Assert.Empty(pending);
    }
}
