using Microsoft.EntityFrameworkCore;

public sealed record GetCollectionDetailsQuery(int CollectionId);

public sealed class CollectionDetailsQueryHandler
{
    private readonly QuotesDbContext _db;

    public CollectionDetailsQueryHandler(QuotesDbContext db)
    {
        _db = db;
    }

    public async Task<CollectionDetailsView?> HandleAsync(
        GetCollectionDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var header = await _db.Collections
            .AsNoTracking()
            .Where(collection => collection.Id == query.CollectionId)
            .Select(collection => new { collection.Id, collection.Name, collection.OwnerId })
            .SingleOrDefaultAsync(cancellationToken);

        if (header is null)
        {
            return null;
        }

        // Quotes has a global filter (!IsDeleted), so soft-deleted quotes drop out of the JOIN.
        var quotes = await (
            from collection in _db.Collections.AsNoTracking()
            where collection.Id == query.CollectionId
            from item in collection.Items
            join quote in _db.Quotes on item.QuoteId equals quote.Id
            orderby item.AddedAt, quote.Id
            select new CollectionQuoteView(quote.Id, quote.Author, quote.Text, item.AddedAt))
            .ToListAsync(cancellationToken);

        return new CollectionDetailsView(
            header.Id,
            header.Name,
            header.OwnerId,
            quotes.Count,
            quotes);
    }
}
