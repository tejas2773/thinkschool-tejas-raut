using Microsoft.EntityFrameworkCore;

public class QuotesDbContext : DbContext
{
    public QuotesDbContext(DbContextOptions<QuotesDbContext> options)
        : base(options)
    {
    }

    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<RefreshToken>(entity =>
{
    entity.HasKey(token => token.Token);

    entity.HasOne<User>()
        .WithMany()
        .HasForeignKey(token => token.UserId);
});

    modelBuilder.Entity<Quote>(entity =>
    {
        entity.HasQueryFilter(q => !q.IsDeleted);

        entity.Property(q => q.Author)
            .HasMaxLength(200);

        entity.HasIndex(q => new { q.IsDeleted, q.Author })
            .HasDatabaseName("IX_Quotes_IsDeleted_Author");
    });

    modelBuilder.Entity<User>()
    .HasIndex(user => user.Email)
    .IsUnique();

    var collection = modelBuilder.Entity<Collection>();

    collection.Property(c => c.Name)
        .IsRequired()
        .HasMaxLength(80);

    collection.OwnsMany(c => c.Items, items =>
    {
        items.ToTable("CollectionItems");
        items.WithOwner().HasForeignKey("CollectionId");
        items.HasKey("CollectionId", nameof(CollectionItem.QuoteId));
        items.Property(item => item.QuoteId).ValueGeneratedNever();
    });

    collection.Navigation(c => c.Items)
        .HasField("_items")
        .UsePropertyAccessMode(PropertyAccessMode.Field);
}
}