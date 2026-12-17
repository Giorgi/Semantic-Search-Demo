using Dapper;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector;
using Pgvector.Dapper;
using Pgvector.EntityFrameworkCore;

namespace SemanticSearchDemo;

static class NewsSearch
{
    private const int ResultCount = 10;

    private const string Sql = """
        SELECT "Id", "Headline", "Category", "Embedding" <=> @query AS "Distance"
        FROM "NewsItems"
        ORDER BY "Embedding" <=> @query
        LIMIT @count
        """;

    private static readonly NpgsqlDataSource DataSource = CreateDataSource();

    private static NpgsqlDataSource CreateDataSource()
    {
        SqlMapper.AddTypeHandler(new VectorTypeHandler());

        var builder = new NpgsqlDataSourceBuilder(Settings.ConnectionString);
        builder.UseVector();
        return builder.Build();
    }

    public static IQueryable<SearchResult> EntityFrameworkQuery(NewsContext context, Vector query) =>
        context.NewsItems
            .OrderBy(item => item.Embedding!.CosineDistance(query))
            .Take(ResultCount)
            .Select(item => new SearchResult(item.Id, item.Headline, item.Category, item.Embedding!.CosineDistance(query)));

    public static async Task<List<SearchResult>> WithEntityFramework(Vector query)
    {
        await using var context = new NewsContext();

        return await EntityFrameworkQuery(context, query).ToListAsync();
    }

    public static async Task<List<SearchResult>> WithDapper(Vector query)
    {
        await using var connection = await DataSource.OpenConnectionAsync();

        var results = await connection.QueryAsync<SearchResult>(Sql, new { query, count = ResultCount });
        return results.AsList();
    }

    public static async Task<List<SearchResult>> WithNpgsql(Vector query)
    {
        await using var command = DataSource.CreateCommand(Sql);
        command.Parameters.AddWithValue("query", query);
        command.Parameters.AddWithValue("count", ResultCount);

        await using var reader = await command.ExecuteReaderAsync();

        var results = new List<SearchResult>();
        while (await reader.ReadAsync())
        {
            results.Add(new SearchResult(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDouble(3)));
        }

        return results;
    }

    // PostgreSQL full-text search, to compare with semantic search.
    public static async Task<List<NewsItem>> ByKeywords(string text)
    {
        await using var context = new NewsContext();

        return await context.NewsItems
            .Where(item => EF.Functions.ToTsVector("english", item.Headline)
                .Matches(EF.Functions.WebSearchToTsQuery("english", text)))
            .OrderByDescending(item => item.Date)
            .Take(ResultCount)
            .ToListAsync();
    }
}
