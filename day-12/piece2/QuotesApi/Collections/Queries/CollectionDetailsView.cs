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
