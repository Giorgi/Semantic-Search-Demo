using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Pgvector;
using System.Text.Json;

namespace SemanticSearchDemo;

static class NewsImporter
{
    private const int SaveBatchSize = 1000;
    private const int EmbeddingBatchSize = 32;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private static readonly HashSet<string> Categories = ["POLITICS", "SCIENCE", "TECH", "WORLD NEWS", "TRAVEL"];

    // Rows are saved in file order, so an interrupted import continues after the last saved row.
    public static async Task Import(int limit, Action<int> reportProgress)
    {
        using var generator = await Embeddings.CreateGenerator();

        int imported;
        await using (var context = new NewsContext())
        {
            imported = await context.NewsItems.CountAsync();
        }

        var batches = File.ReadLines(Path.Combine(AppContext.BaseDirectory, "News.json"))
            .Select(line => JsonSerializer.Deserialize<NewsItem>(line, JsonOptions)!)
            .Where(item => Categories.Contains(item.Category) && !string.IsNullOrWhiteSpace(item.Headline))
            .Take(limit)
            .Skip(imported)
            .Chunk(SaveBatchSize);

        foreach (var batch in batches)
        {
            // Texts in one call are padded to the longest one, so similar lengths go together.
            foreach (var items in batch.OrderBy(item => item.Headline.Length).Chunk(EmbeddingBatchSize))
            {
                var embeddings = await generator.GenerateAsync(items.Select(item => Embeddings.ForDocument(item.Headline)));

                foreach (var (item, embedding) in items.Zip(embeddings))
                {
                    item.Embedding = new Vector(embedding.Vector);
                }
            }

            await using var context = new NewsContext();
            context.NewsItems.AddRange(batch);
            await context.SaveChangesAsync();

            imported += batch.Length;
            reportProgress(imported);
        }
    }
}
