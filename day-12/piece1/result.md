# Day 12 — Read models and CQRS-lite for Collections

## 1. Command handler

**CollectionCommandHandler.cs**

```csharp
using Microsoft.EntityFrameworkCore;

public sealed class CollectionCommandHandler
{
    private readonly ICollectionRepository _repository;
    private readonly CollectionService _service;

    public CollectionCommandHandler(
        ICollectionRepository repository,
        CollectionService service)
    {
        _repository = repository;
        _service = service;
    }

    public async Task<(Collection? Collection, string? Error)> HandleAsync(
        CreateCollectionCommand command,
        CancellationToken cancellationToken)
    {
        Collection collection;

        try
        {
            collection = new Collection(command.Name, command.OwnerId);
        }
        catch (ArgumentException ex)
        {
            return (null, ex.Message);
        }

        await _repository.Add(collection, cancellationToken);
        return (collection, null);
    }

    // QuotesDbContext is a method parameter (not a constructor dependency) so that
    // Create and Remove never resolve a DbContext they don't use.
    public async Task<CollectionCommandResult> HandleAsync(
        AddQuoteToCollectionCommand command,
        QuotesDbContext db,
        CancellationToken cancellationToken)
    {
        var collection = await _repository.GetById(command.CollectionId, cancellationToken);

        if (collection is null)
        {
            return new(CollectionCommandStatus.NotFound, "Collection not found.");
        }

        if (!await db.Quotes.AnyAsync(quote => quote.Id == command.QuoteId, cancellationToken))
        {
            return new(CollectionCommandStatus.NotFound, "Quote not found.");
        }

        try
        {
            _service.AddQuote(collection, command.QuoteId);
        }
        catch (InvalidOperationException ex)
        {
            return new(CollectionCommandStatus.Invalid, ex.Message);
        }

        await _repository.Update(collection, cancellationToken);
        return new(CollectionCommandStatus.Success);
    }

    public async Task<CollectionCommandResult> HandleAsync(
        RemoveQuoteFromCollectionCommand command,
        CancellationToken cancellationToken)
    {
        var collection = await _repository.GetById(command.CollectionId, cancellationToken);

        if (collection is null)
        {
            return new(CollectionCommandStatus.NotFound);
        }

        try
        {
            collection.RemoveItem(command.QuoteId);
        }
        catch (InvalidOperationException)
        {
            return new(CollectionCommandStatus.NotFound);
        }

        await _repository.Update(collection, cancellationToken);
        return new(CollectionCommandStatus.Success);
    }
}
```

## 2. Query and read model

**CollectionDetailsQueryHandler.cs**

```csharp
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
```

**CollectionDetailsView.cs**

```csharp
public sealed record CollectionDetailsView(
    int Id,
    string Name,
    int OwnerId,
    int ItemCount,
    IReadOnlyList<CollectionQuoteView> Quotes);

public sealed record CollectionQuoteView(
    int QuoteId,
    string Author,
    string Text,
    DateTime AddedAt);
```

## 3. What got simpler?

I can change the fields shown on the collection screen without changing how the API validates, adds or removes quotes.
