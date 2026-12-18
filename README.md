# Semantic Search Demo - PostgreSQL and pgvector

A sample app that implements semantic search in .NET with PostgreSQL and [pgvector](https://github.com/pgvector/pgvector). It generates vector embeddings with [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai) and runs the same search with Entity Framework Core, Dapper and Npgsql, using [pgvector-dotnet](https://github.com/pgvector/pgvector-dotnet).

## Prerequisites

- .NET 11 SDK
- PostgreSQL with pgvector. The quickest way is Docker:

  ```bash
  docker run -d --name pgvector -p 5432:5432 -e POSTGRES_PASSWORD=<password> pgvector/pgvector:1.0.0-pg18
  ```

The embedding model, EmbeddingGemma 2, runs inside the app, so you don't need an API key. The first run downloads it (about 170 MB). To use something else, see [Other ways to generate embeddings](#other-ways-to-generate-embeddings).

## Running the demo

Run these commands in the `SemanticSearchDemo` folder:

```bash
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Database=semantic_search;Username=postgres;Password=<password>"

dotnet run -- import                             # create the database, embed about 53K headlines and save them
dotnet run -- search "flight that disappeared"   # exact search
dotnet run -- index                              # create the HNSW index
dotnet run -- search "flight that disappeared"   # search with the index
dotnet run -- sql                                # show the SQL that EF Core generates
```

`import 1000` imports only the first 1,000 headlines. An interrupted import continues where it stopped.

## Other ways to generate embeddings

The rest of the code only uses `IEmbeddingGenerator`, so you can switch by changing `CreateGenerator()` in `Embeddings.cs`.

Vectors from different models can't be compared. If you change the model, also set `Dimensions` to the size of its vectors, remove the EmbeddingGemma prefixes from `ForDocument()` and `ForQuery()`, add a migration and import the data into an empty table.

### Ollama

[Ollama](https://ollama.com) has the same model, so `Dimensions` and the prefixes stay as they are.

```bash
ollama pull embeddinggemma-2:270m-q8_0-text
dotnet add package OllamaSharp
```

```csharp
return new OllamaApiClient(new Uri("http://localhost:11434"), "embeddinggemma-2:270m-q8_0-text");
```

### Foundry Local

[Foundry Local](https://learn.microsoft.com/en-us/azure/foundry-local/) is Microsoft's way to run models on your own computer. It doesn't implement `IEmbeddingGenerator`, but it has a local web server that works with the OpenAI client. It doesn't offer EmbeddingGemma, so this uses Qwen3, which has 1024 dimensions.

```bash
dotnet add package Microsoft.AI.Foundry.Local
```

```csharp
const string url = "http://127.0.0.1:52791";

await FoundryLocalManager.CreateAsync(
    new Configuration { AppName = "semantic_search_demo", Web = new Configuration.WebService { Urls = url } },
    NullLogger.Instance);

var catalog = await FoundryLocalManager.Instance.GetCatalogAsync();
var model = await catalog.GetModelAsync("qwen3-embedding-0.6b")
    ?? throw new InvalidOperationException("The model isn't in the catalog.");

if (!await model.IsCachedAsync())
{
    await model.DownloadAsync();
}

await model.LoadAsync();
await FoundryLocalManager.Instance.StartWebServiceAsync();

return new OpenAIClient(new ApiKeyCredential("not-needed"), new OpenAIClientOptions { Endpoint = new Uri($"{url}/v1") })
    .GetEmbeddingClient(model.Id)
    .AsIEmbeddingGenerator();
```

### OpenAI

`text-embedding-3-small` has 1536 dimensions.

```bash
dotnet user-secrets set "OpenAI:ApiKey" "<key>"
```

```csharp
return new OpenAIClient(Settings.OpenAIKey)
    .GetEmbeddingClient("text-embedding-3-small")
    .AsIEmbeddingGenerator();
```

## Dataset

`News.json` is the [News Category Dataset](https://www.kaggle.com/datasets/rmisra/news-category-dataset) by Rishabh Misra, licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) ([paper](https://arxiv.org/abs/2209.11429)). The MIT license covers the code, not the data. The demo uses five of its categories.

## Useful resources

 - [The Illustrated Word2vec](https://jalammar.github.io/illustrated-word2vec/)
 - [Vector Embeddings Explained](https://weaviate.io/blog/vector-embeddings-explained)
 - [Distance Metrics in Vector Search](https://weaviate.io/blog/distance-metrics-in-vector-search)
 - [Why is Vector Search so fast?](https://weaviate.io/blog/why-is-vector-search-so-fast)
 - [Vectors are the new JSON in PostgreSQL](https://jkatz05.com/post/postgres/vectors-json-postgresql/)
 - [Vectors are the new JSON (PGConf.EU 2023 Recording)](https://www.youtube.com/watch?v=D_1zunKblAU)
 - [Postgres is all you need, even for vectors](https://anyblockers.com/posts/postgres-is-all-you-need-even-for-vectors)
 - [Vector Indexes in Postgres using pgvector: IVFFlat vs HNSW](https://tembo.io/blog/vector-indexes-in-pgvector)
 - [Understanding vector search and HNSW index with pgvector](https://neon.tech/blog/understanding-vector-search-and-hnsw-index-with-pgvector)
 - [Using Vector Databases for Multimodal Embeddings and Search - Zain Hasan - NDC London 2024](https://www.youtube.com/watch?v=2O81YU_VHDc)
