public class Quote
{
    public int Id { get; set; }
    public string Author { get; set; } = string.Empty;
    public string QuoteText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsDeleted { get; set; }
}