using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Pgvector;
using System.Text.Json;

namespace SemanticSearchDemo;

static class NewsImporter
{
    private const int BatchSize = 1000;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    private static readonly HashSet<string> Categories = ["POLITICS", "SCIENCE", "TECH", "WORLD NEWS", "TRAVEL"];

    // Rows are saved in file order, so an interrupted import continues after the last saved row.
    public static async Task Import(int limit, Action<int> reportProgress)
    {
        using var generator = Embeddings.CreateGenerator();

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
            .Chunk(BatchSize);

        foreach (var batch in batches)
        {
            var embeddings = await generator.GenerateAsync(batch.Select(item => item.Headline));

            foreach (var (item, embedding) in batch.Zip(embeddings))
            {
                item.Embedding = new Vector(embedding.Vector);
            }

            await using var context = new NewsContext();
            context.NewsItems.AddRange(batch);
            await context.SaveChangesAsync();

            imported += batch.Length;
            reportProgress(imported);
        }
    }
}
