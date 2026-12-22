public sealed record CreateCollectionCommand(string Name, int OwnerId);

public sealed record AddQuoteToCollectionCommand(int CollectionId, int QuoteId);

public sealed record RemoveQuoteFromCollectionCommand(int CollectionId, int QuoteId);

public enum CollectionCommandStatus
{
    Success,
    NotFound,
    Invalid
}

public sealed record CollectionCommandResult(
    CollectionCommandStatus Status,
    string? Error = null);
