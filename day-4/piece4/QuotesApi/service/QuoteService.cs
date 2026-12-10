public class QuoteService
{
    private readonly IQuoteRepository _repository;
    private readonly ILogger<QuoteService> _logger;

    public QuoteService(
        IQuoteRepository repository,
        ILogger<QuoteService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public Task<List<Quote>> GetPageAsync(
        int page,
        int size,
        CancellationToken cancellationToken)
    {
        return _repository.GetPageAsync(page, size, cancellationToken);
    }

    public async Task<(Quote? Quote, IReadOnlyList<DomainError> Errors)> CreateAsync(
        string? author,
        string? text,
        CancellationToken cancellationToken,
        string? ownerKey = null)
    {
        var result = Quote.Create(author, text, ownerKey);

        if (result.Quote is null)
        {
            return result;
        }

        await _repository.AddAsync(result.Quote, cancellationToken);
        _logger.LogInformation("Created quote {QuoteId}", result.Quote.Id);

        return result;
    }

    public Task<Quote?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return _repository.DeleteAsync(id, cancellationToken);
    }
}