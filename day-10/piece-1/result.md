# Day 10 — EF Core change tracking and AsNoTracking()

## What is AsNoTracking() - 
In our experiment, both queries retrieved 10,000 distinct records
and created 10,000 C# objects.

By default, EF Core maintains additional information about each
object, such as its entity state and original property values,
which increases memory allocation.

Whereas AsNoTracking() creates the same number of objects without
maintaining additional tracking information, resulting in lower
memory allocation and reduced processing overhead.

**Key takeaway:** AsNoTracking() skips change tracking, not object creation.

## Identity resolution

I queried quote ID 1 twice within the same DbContext, using a fresh context for each mode.

| Mode | ReferenceEquals | Tracked entities | Entity state |
|---|---|---:|---|
| Default tracking | True | 1 | Unchanged |
| AsNoTracking() | False | 0 | Detached |

Tracking reused the same Quote object for both reads. AsNoTracking() returned two separate objects.

## Reading 10,000 rows

I ran each query in a fresh AppDbContext against Day8IndexDB.dbo.QuotesIndexDemo. Ordering by Id selected the same 10,000 rows from the 100,000-row table.

```csharp
// Default tracking
await using (var context = new AppDbContext())
{
    var quotes = await context.Quotes
        .OrderBy(q => q.Id)
        .Take(10000)
        .ToListAsync();
}

// Without tracking
await using (var context = new AppDbContext())
{
    var quotes = await context.Quotes
        .AsNoTracking()
        .OrderBy(q => q.Id)
        .Take(10000)
        .ToListAsync();
}
```

## Results

I measured elapsed time with Stopwatch and calculated process-wide managed allocations from the difference between GC.GetTotalAllocatedBytes(true) readings before and after each query.

| Metric | Default tracking | AsNoTracking() | Reduction |
|---|---:|---:|---:|
| Elapsed time | 272.89 ms | 73.31 ms | 199.58 ms (73.14%) |
| Managed allocations | 10.99 MiB | 5.31 MiB | 5.68 MiB (51.68%) |

Both queries created Quote objects for 10,000 distinct IDs. Tracking had no repeated IDs to reuse and required extra memory for tracking entries and original values.

I measured each query once, with tracking first. Startup costs and caching may have affected the timing difference.

## When I would avoid AsNoTracking()

I would use tracking when I plan to edit a retrieved quote and rely on SaveChangesAsync() to detect and save the changes in the same DbContext.
