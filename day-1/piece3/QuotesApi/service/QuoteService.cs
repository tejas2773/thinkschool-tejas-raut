public class QuoteService
{
    private readonly IQuoteRepository _repository;
    private readonly ILogger<QuoteService> _logger;

    public QuoteService(IQuoteRepository repository,ILogger<QuoteService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public Task<List<Quote>> GetPageAsync(int page, int size, CancellationToken cancellationToken)
    {
        return _repository.GetPageAsync(page, size, cancellationToken);
    }

    public async Task<Quote> CreateAsync(string author, string text, CancellationToken cancellationToken){
        var quote = new Quote
        {
            Author = author,
            Text = text
        };

        await _repository.AddAsync(quote, cancellationToken);
        _logger.LogInformation("Created quote {QuoteId}", quote.Id);
        return quote;
    }

    public Task<Quote?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return _repository.GetByIdAsync(id, cancellationToken);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        return _repository.DeleteAsync(id, cancellationToken);
    }

}