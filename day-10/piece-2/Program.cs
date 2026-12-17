using Microsoft.EntityFrameworkCore;
using DotNetEnv;

Env.Load();

await using var context = new AppDbContext();

// 1. Original Query - Whole Entity
Console.WriteLine("----- Original Query -----");

var author = "Author_500";

var quotes = await context.Quotes
    .Where(q => q.Author == author)
    .ToListAsync();

Console.WriteLine($"Rows fetched: {quotes.Count}");


// 2. Projected Query
Console.WriteLine("\n----- Projected Query -----");

var projectedQuotes = await context.Quotes
    .Where(q => q.Author == author)
    .Select(q => new QuoteDto
    {
        Author = q.Author,
        QuoteText = q.QuoteText
    })
    .ToListAsync();

Console.WriteLine($"Rows fetched: {projectedQuotes.Count}");


// 3. Client-Side Evaluation
Console.WriteLine("\n----- Client-Side Evaluation -----");

var clientQuotes = context.Quotes
    .AsEnumerable()
    .Where(q => q.Author == author)
    .ToList();

Console.WriteLine($"Rows after filtering: {clientQuotes.Count}");


// 4. Fixed - Server-Side Evaluation
Console.WriteLine("\n----- Server-Side Evaluation -----");

var serverQuotes = await context.Quotes
    .Where(q => q.Author == author)
    .ToListAsync();

Console.WriteLine($"Rows fetched: {serverQuotes.Count}");