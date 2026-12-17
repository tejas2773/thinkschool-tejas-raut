using Microsoft.EntityFrameworkCore;
using DotNetEnv;
using System.Diagnostics;

Env.Load();

// Identity Resolution

// 1. With Tracking
await using (var context = new AppDbContext())
{
    Console.WriteLine("----- With Tracking -----");

    var quote1 = await context.Quotes
        .FirstAsync(q => q.Id == 1);

    var quote2 = await context.Quotes
        .FirstAsync(q => q.Id == 1);

    Console.WriteLine($"Same Object: {ReferenceEquals(quote1, quote2)}");

    Console.WriteLine($"Tracked Entities: {context.ChangeTracker.Entries().Count()}");

    Console.WriteLine($"Entity State: {context.Entry(quote1).State}");
}

// 2. Without Tracking
await using (var context = new AppDbContext())
{
    Console.WriteLine("\n----- Without Tracking -----");

    var quote1 = await context.Quotes
        .AsNoTracking()
        .FirstAsync(q => q.Id == 1);

    var quote2 = await context.Quotes
        .AsNoTracking()
        .FirstAsync(q => q.Id == 1);

    Console.WriteLine($"Same Object: {ReferenceEquals(quote1, quote2)}");

    Console.WriteLine($"Tracked Entities: {context.ChangeTracker.Entries().Count()}");

    Console.WriteLine($"Entity State: {context.Entry(quote1).State}");
}

// Memory Usage with Tracking vs Without Tracking

await using (var context = new AppDbContext())
{
    long before = GC.GetTotalAllocatedBytes(true);
    var sw = Stopwatch.StartNew();

    var quotes = await context.Quotes
        .OrderBy(q => q.Id)
        .Take(10000)
        .ToListAsync();

    sw.Stop();
    long after = GC.GetTotalAllocatedBytes(true);

    Console.WriteLine("\n--- With Tracking ---");
    Console.WriteLine($"Rows: {quotes.Count}");
    Console.WriteLine($"Time: {sw.Elapsed.TotalMilliseconds:F2} ms");
    Console.WriteLine($"Allocation: {(after - before) / 1048576.0:F2} MiB");
}

// 

await using (var context = new AppDbContext())
{
    long before = GC.GetTotalAllocatedBytes(true);
    var sw = Stopwatch.StartNew();

    var quotes = await context.Quotes
        .AsNoTracking()
        .OrderBy(q => q.Id)
        .Take(10000)
        .ToListAsync();

    sw.Stop();
    long after = GC.GetTotalAllocatedBytes(true);

    Console.WriteLine("\n--- Without Tracking ---");
    Console.WriteLine($"Rows: {quotes.Count}");
    Console.WriteLine($"Time: {sw.Elapsed.TotalMilliseconds:F2} ms");
    Console.WriteLine($"Allocation: {(after - before) / 1048576.0:F2} MiB");
}


