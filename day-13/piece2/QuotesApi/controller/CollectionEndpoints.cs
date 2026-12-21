public static class CollectionEndpoints
{
    public static void MapCollectionEndpoints(this WebApplication app)
    {
        var collections = app.MapGroup("/collections");

        collections.MapPost("/", CreateCollection).RequireAuthorization();
        collections.MapPost("/{id:int}/items/{quoteId:int}", AddQuote).RequireAuthorization();
        collections.MapDelete("/{id:int}/items/{quoteId:int}", RemoveQuote).RequireAuthorization();
        collections.MapGet("/{id:int}", GetCollectionDetails).RequireAuthorization();
    }

    private static async Task<IResult> CreateCollection(
        CreateCollectionRequest request,
        CollectionCommandHandler handler,
        CancellationToken cancellationToken)
    {
        var (collection, error) = await handler.HandleAsync(
            new CreateCollectionCommand(request.Name, request.OwnerId),
            cancellationToken);

        if (collection is null)
        {
            return Results.BadRequest(error);
        }

        return Results.Json(collection, statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> AddQuote(
        int id,
        int quoteId,
        CollectionCommandHandler handler,
        QuotesDbContext db,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new AddQuoteToCollectionCommand(id, quoteId),
            db,
            cancellationToken);

        return result.Status switch
        {
            CollectionCommandStatus.Success => Results.NoContent(),
            CollectionCommandStatus.NotFound => Results.NotFound(result.Error),
            _ => Results.Problem(
                detail: result.Error,
                statusCode: StatusCodes.Status400BadRequest)
        };
    }

    private static async Task<IResult> RemoveQuote(
        int id,
        int quoteId,
        CollectionCommandHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new RemoveQuoteFromCollectionCommand(id, quoteId),
            cancellationToken);

        return result.Status == CollectionCommandStatus.Success
            ? Results.NoContent()
            : Results.NotFound();
    }

    private static async Task<IResult> GetCollectionDetails(
        int id,
        CollectionDetailsQueryHandler handler,
        CancellationToken cancellationToken)
    {
        var view = await handler.HandleAsync(
            new GetCollectionDetailsQuery(id),
            cancellationToken);

        return view is null ? Results.NotFound() : Results.Ok(view);
    }

    public sealed record CreateCollectionRequest(string Name, int OwnerId);
}
