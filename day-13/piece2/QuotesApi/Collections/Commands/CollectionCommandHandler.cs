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
