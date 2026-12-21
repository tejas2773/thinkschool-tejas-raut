using System.Diagnostics;
using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
public static class QuoteEndpoints
{
    public static void MapQuoteEndpoints(this WebApplication app)
    {
        app.MapGet("/api/quotes", GetQuotesAsync);
        app.MapPost("/api/quotes", CreateQuoteAsync).RequireAuthorization().RequireAuthorization("can-create-quotes");
        app.MapGet("/api/quotes/{id:int}", GetQuoteByIdAsync);
        app.MapDelete("/api/quotes/{id:int}", DeleteQuoteAsync).RequireAuthorization();
        app.MapGet("/api/quotes/slow", GetQuoteCountsSlowAsync);

        // Timing comparison of the EF Core and Dapper versions of the /slow query.
        app.MapGet("/api/quotes/slow/compare", CompareQuoteCountsAsync);
    }

    // One grouped query since Day 11: returns { author: count } for all active quotes.
    private static async Task<IResult> GetQuoteCountsSlowAsync(
    QuotesDbContext db,
    CancellationToken cancellationToken)
    {
        var counts = await CountQuotesByAuthorWithEfAsync(db, cancellationToken);

        return Results.Ok(counts);
    }

    // EF Core version. The global query filter (!IsDeleted) is added by EF automatically.
    private static Task<Dictionary<string, int>> CountQuotesByAuthorWithEfAsync(
    QuotesDbContext db,
    CancellationToken cancellationToken)
    {
        return db.Quotes
            .GroupBy(quote => quote.Author)
            .Select(group => new
            {
                Author = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
            item => item.Author,
            item => item.Count,
            cancellationToken);
    }

    // Same query as the EF version, written by hand. Dapper does not know about EF's
    // global query filter, so the soft-delete condition must be written here explicitly.
    private const string QuoteCountsByAuthorSql = """
        SELECT [Author], COUNT(*) AS [Count]
        FROM [Quotes]
        WHERE [IsDeleted] = CAST(0 AS bit)
        GROUP BY [Author];
        """;

    // Dapper version. Reuses the SqlConnection EF already manages (same connection string, same pool).
    private static async Task<Dictionary<string, int>> CountQuotesByAuthorWithDapperAsync(
    QuotesDbContext db,
    CancellationToken cancellationToken)
    {
        // Owned by EF: do not dispose. Dapper opens it if closed and closes it again afterwards.
        var connection = db.Database.GetDbConnection();

        var rows = await connection.QueryAsync<(string Author, int Count)>(
            new CommandDefinition(QuoteCountsByAuthorSql, cancellationToken: cancellationToken));

        return rows.ToDictionary(row => row.Author, row => row.Count);
    }

    // Timing comparison of the two implementations above.
    private static async Task<IResult> CompareQuoteCountsAsync(
    QuotesDbContext db,
    CancellationToken cancellationToken)
    {
        const int warmupCount = 5;
        const int measuredCount = 50;

        // Warm-up: EF's first-run query compilation and Dapper's first-run mapper setup
        // happen here, so they are not counted in the measurements.
        for (var i = 0; i < warmupCount; i++)
        {
            await CountQuotesByAuthorWithEfAsync(db, cancellationToken);
            await CountQuotesByAuthorWithDapperAsync(db, cancellationToken);
        }

        var efTimings = new List<double>(measuredCount);
        var dapperTimings = new List<double>(measuredCount);
        var sameResults = true;
        Dictionary<string, int> efCounts = [];

        for (var i = 0; i < measuredCount; i++)
        {
            Dictionary<string, int> dapperCounts;

            // Alternate which implementation runs first, so neither always benefits from going second.
            if (i % 2 == 0)
            {
                efCounts = await TimeAsync(() => CountQuotesByAuthorWithEfAsync(db, cancellationToken), efTimings);
                dapperCounts = await TimeAsync(() => CountQuotesByAuthorWithDapperAsync(db, cancellationToken), dapperTimings);
            }
            else
            {
                dapperCounts = await TimeAsync(() => CountQuotesByAuthorWithDapperAsync(db, cancellationToken), dapperTimings);
                efCounts = await TimeAsync(() => CountQuotesByAuthorWithEfAsync(db, cancellationToken), efTimings);
            }

            // Checked for every measured pair, after both timings have stopped.
            sameResults &= HaveSameCounts(efCounts, dapperCounts);
        }

        return Results.Ok(new
        {
            warmupCount,
            measuredCount,
            authorCount = efCounts.Count,
            totalQuoteCount = efCounts.Values.Sum(),
            sameResults,
            efCore = Summarize(efTimings),
            dapper = Summarize(dapperTimings)
        });

        // Timing boundary: starts just before the query is sent and stops after every row is
        // read and the dictionary is built. HTTP and JSON serialization are outside it.
        static async Task<Dictionary<string, int>> TimeAsync(
            Func<Task<Dictionary<string, int>>> query,
            List<double> timings)
        {
            var start = Stopwatch.GetTimestamp();
            var result = await query();
            timings.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            return result;
        }

        static bool HaveSameCounts(Dictionary<string, int> ef, Dictionary<string, int> dapper)
        {
            return ef.Count == dapper.Count &&
                ef.All(pair => dapper.TryGetValue(pair.Key, out var count) && count == pair.Value);
        }

        static object Summarize(List<double> timings)
        {
            timings.Sort();
            var median = (timings[(timings.Count - 1) / 2] + timings[timings.Count / 2]) / 2;

            return new
            {
                medianMs = median,
                meanMs = timings.Average(),
                minMs = timings[0],
                maxMs = timings[^1]
            };
        }
    }

    private static async Task<IResult> GetQuotesAsync(
    string? page,
    string? size,
    QuoteService service,
    CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        // converting string to int and stored into pageNumber
        if (!int.TryParse(page, out var pageNumber) || pageNumber < 1)
        {
            errors["page"] = new[] { "Page must be a positive integer." };
        }

        // converting string to int and stored into pageSize
        if (!int.TryParse(size, out var pageSize) || pageSize < 1)
        {
            errors["size"] = new[] { "Size must be a positive integer." };
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        // How many records to skips
        if ((long)(pageNumber - 1) * pageSize > int.MaxValue)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["page"] = new[] { "Page is too large for the requested size." }
            });
        }

        var quotes = await service.GetPageAsync(
            pageNumber, pageSize, cancellationToken);

        return Results.Ok(quotes);
    }

    internal static string? GetOwnerKey(ClaimsPrincipal user)
{
    var issuer = user.FindFirst("iss")?.Value;
    var subject = user.FindFirst("sub")?.Value
        ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    if (string.IsNullOrWhiteSpace(issuer) ||
        string.IsNullOrWhiteSpace(subject))
    {
        return null;
    }

    return $"{issuer}|{subject}";
}

    private static async Task<IResult> CreateQuoteAsync(
    CreateQuoteRequest request,
    QuoteService service,
    CancellationToken cancellationToken,
    ClaimsPrincipal user,
    ILoggerFactory loggerFactory)
    {
        loggerFactory.CreateLogger(nameof(QuoteEndpoints)).LogInformation(
            "Create quote request received for author {Author}", request.Author);

        // Generating Ownerkey
        var ownerKey = GetOwnerKey(user);

        if (ownerKey is null)
        {
            return Results.Forbid();
        }

        var (quote, errors) = await service.CreateAsync(
            request.Author, request.Text, cancellationToken, ownerKey);

        if (quote is null)
        {
            return Results.ValidationProblem(errors
                .GroupBy(error => error.Field)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Message).ToArray()));
        }

        return Results.Ok(quote);
    }

    private static async Task<IResult> GetQuoteByIdAsync(
    int id,
    QuoteService service,
    CancellationToken cancellationToken)
    {
        var quote = await service.GetByIdAsync(id, cancellationToken);

        if (quote is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(quote);
    }

    private static async Task<IResult> DeleteQuoteAsync(
    int id,
    QuoteService service,
    ClaimsPrincipal user,
    IAuthorizationService authorization,
    CancellationToken cancellationToken)
{
    var quote = await service.GetByIdAsync(id, cancellationToken);

    if (quote is null)
    {
        return Results.NotFound();
    }

    var result = await authorization.AuthorizeAsync(
        user, quote, "can-delete-quote");

    if (!result.Succeeded)
    {
        return Results.Forbid();
    }

    var deleted = await service.DeleteAsync(id, cancellationToken);
    return deleted ? Results.NoContent() : Results.NotFound();
}

}