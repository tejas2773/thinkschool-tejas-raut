using Microsoft.EntityFrameworkCore;

public class CollectionRepository : ICollectionRepository
{
    private readonly QuotesDbContext _db;

    public CollectionRepository(QuotesDbContext db)
    {
        _db = db;
    }

    public Task<Collection?> GetById(int id)
    {
        return _db.Collections
            .AsTracking()
            .SingleOrDefaultAsync(collection => collection.Id == id);
    }

    public async Task Add(Collection collection)
    {
        _db.Collections.Add(collection);
        await _db.SaveChangesAsync();
    }

    public async Task Update(Collection collection)
    {
        await _db.SaveChangesAsync();
    }

    public async Task Delete(Collection collection)
    {
        _db.Collections.Remove(collection);
        await _db.SaveChangesAsync();
    }
}