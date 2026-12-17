using Microsoft.EntityFrameworkCore;

namespace SemanticSearchDemo;

class NewsContext : DbContext
{
    public DbSet<NewsItem> NewsItems => Set<NewsItem>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseNpgsql(Settings.ConnectionString, options => options.UseVector());
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<NewsItem>(entity =>
        {
            entity.Property(item => item.Link).HasMaxLength(400);
            entity.Property(item => item.Headline).HasMaxLength(400);
            entity.Property(item => item.Category).HasMaxLength(30);
            entity.Property(item => item.ShortDescription).HasMaxLength(4000);
            entity.Property(item => item.Authors).HasMaxLength(400);

            entity.Property(item => item.Embedding).HasColumnType($"vector({Embeddings.Dimensions})");

            // The embedding is only used inside the database, so don't load it with every entity.
            entity.Property(item => item.Embedding).Metadata.IsAutoLoaded = false;

            entity.HasIndex(item => item.Embedding)
                .HasMethod("hnsw")
                .HasOperators("vector_cosine_ops");
        });
    }
}
