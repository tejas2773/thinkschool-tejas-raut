public static class QuoteEndpoints
{
    public static void MapQuoteEndpoints(this WebApplication app)
    {
        app.MapGet("/api/quotes", GetQuotesAsync);
        app.MapPost("/api/quotes", CreateQuoteAsync).RequireAuthorization();
        app.MapGet("/api/quotes/{id:int}", GetQuoteByIdAsync);
        app.MapDelete("/api/quotes/{id:int}", DeleteQuoteAsync).RequireAuthorization();
    }

    private static async Task<IResult> GetQuotesAsync(
    string? page,
    string? size,
    QuoteService service,
    CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (!int.TryParse(page, out var pageNumber) || pageNumber < 1)
        {
            errors["page"] = new[] { "Page must be a positive integer." };
        }

        if (!int.TryParse(size, out var pageSize) || pageSize < 1)
        {
            errors["size"] = new[] { "Size must be a positive integer." };
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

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

    private static async Task<IResult> CreateQuoteAsync(CreateQuoteRequest request,QuoteService service,CancellationToken cancellationToken)
    {
        var (quote, errors) = await service.CreateAsync(request.Author, request.Text, cancellationToken);

        if (quote is null)
        {
            return Results.ValidationProblem(errors
                .GroupBy(e => e.Field)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()));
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
    CancellationToken cancellationToken)
    {
        var deleted = await service.DeleteAsync(id, cancellationToken);

        if (!deleted)
        {
            return Results.NotFound();
        }

        return Results.NoContent();
    }

}