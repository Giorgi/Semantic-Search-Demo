using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.AI;
using Pgvector;
using SemanticSearchDemo;
using Spectre.Console;
using System.Diagnostics;

Console.OutputEncoding = System.Text.Encoding.UTF8;

switch (args)
{
    case ["import"]:
        await Import(int.MaxValue);
        break;
    case ["import", var limit]:
        await Import(int.Parse(limit));
        break;
    case ["index"]:
        await CreateIndex();
        break;
    case ["search", var text]:
        await Search(text);
        break;
    case ["sql"]:
        ShowSql();
        break;
    default:
        Console.WriteLine("""
            Usage:
              import [count]   create the table, embed the headlines and save them
              index            create the HNSW index (faster after importing)
              search "<text>"  search by keywords and by meaning
              sql              show the SQL that EF Core generates
            """);
        break;
}

async Task Import(int limit)
{
    await Migrate("InitialCreate");

    var stopwatch = Stopwatch.StartNew();
    await NewsImporter.Import(limit, count => AnsiConsole.MarkupLineInterpolated($"[green]{count}[/] headlines saved"));
    AnsiConsole.MarkupLineInterpolated($"Finished in {stopwatch.Elapsed:hh\\:mm\\:ss}");
}

async Task CreateIndex()
{
    var stopwatch = Stopwatch.StartNew();
    await Migrate("VectorIndex");
    AnsiConsole.MarkupLineInterpolated($"Index created in {stopwatch.Elapsed.TotalSeconds:F1} seconds");
}

// Importing again after the index exists must not roll it back, so only missing migrations are applied.
async Task Migrate(string migration)
{
    await using var context = new NewsContext();
    context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));

    var pending = await context.Database.GetPendingMigrationsAsync();
    if (pending.Any(id => id.EndsWith($"_{migration}")))
    {
        await context.GetService<IMigrator>().MigrateAsync(migration);
    }
}

async Task Search(string text)
{
    var keywordResults = await NewsSearch.ByKeywords(text);
    Render("Keyword search", keywordResults.Select(item => ("", item.Headline)));

    using var generator = await Embeddings.CreateGenerator();
    var query = new Vector(await generator.GenerateVectorAsync(Embeddings.ForQuery(text)));

    await Measure("EF Core", () => NewsSearch.WithEntityFramework(query));
    await Measure("Dapper", () => NewsSearch.WithDapper(query));
    await Measure("Npgsql", () => NewsSearch.WithNpgsql(query));
}

async Task Measure(string title, Func<Task<List<SearchResult>>> search)
{
    await search(); // Warm up, so that opening the first connection isn't measured.

    var stopwatch = Stopwatch.StartNew();
    var results = await search();
    stopwatch.Stop();

    Render($"{title}, {stopwatch.Elapsed.TotalMilliseconds:F1} ms", results.Select(result => (result.Distance.ToString("F4"), result.Headline)));
}

void Render(string title, IEnumerable<(string Distance, string Headline)> rows)
{
    var table = new Table().Title(Markup.Escape(title)).AddColumn("Distance").AddColumn("Headline");

    foreach (var (distance, headline) in rows)
    {
        table.AddRow(Markup.Escape(distance), Markup.Escape(headline));
    }

    AnsiConsole.Write(table);
}

void ShowSql()
{
    using var context = new NewsContext();
    var query = new Vector(new float[Embeddings.Dimensions]);

    // ToQueryString() writes all the numbers of the vector as a comment, so leave those lines out.
    static string WithoutParameters(string sql) =>
        string.Join('\n', sql.Split('\n').Where(line => !line.StartsWith("--"))).Trim();

    Console.WriteLine(WithoutParameters(NewsSearch.EntityFrameworkQuery(context, query).ToQueryString()));
    Console.WriteLine();
    Console.WriteLine(WithoutParameters(context.NewsItems.Take(10).ToQueryString()));
}
