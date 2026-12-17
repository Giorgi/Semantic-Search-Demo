# Semantic Search Demo - PostgreSQL and pgvector

A sample app that implements semantic search in .NET with PostgreSQL and [pgvector](https://github.com/pgvector/pgvector). It generates vector embeddings with [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai) and runs the same search with Entity Framework Core, Dapper and Npgsql, using [pgvector-dotnet](https://github.com/pgvector/pgvector-dotnet).

## Prerequisites

- .NET 11 SDK
- PostgreSQL with pgvector. The quickest way is Docker:

  ```bash
  docker run -d --name pgvector -p 5432:5432 -e POSTGRES_PASSWORD=<password> pgvector/pgvector:1.0.0-pg18
  ```

- An OpenAI API key. To use a local model instead, see [Using a local model](#using-a-local-model).

## Running the demo

Run these commands in the `SemanticSearchDemo` folder:

```bash
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Database=semantic_search;Username=postgres;Password=<password>"
dotnet user-secrets set "OpenAI:ApiKey" "<key>"

dotnet run -- import                             # create the database, embed about 53K headlines and save them
dotnet run -- search "flight that disappeared"   # exact search
dotnet run -- index                              # create the HNSW index
dotnet run -- search "flight that disappeared"   # search with the index
dotnet run -- sql                                # show the SQL that EF Core generates
```

`import 1000` imports only the first 1,000 headlines. An interrupted import continues where it stopped.

## Using a local model

`Embeddings.cs` also has a generator for [Ollama](https://ollama.com). Return it from `CreateGenerator()`, set `Dimensions` to the size of the model's vectors (1024 for `snowflake-arctic-embed2`), add a migration and import the data into an empty table. Vectors from different models can't be compared.

## Dataset

`News.json` is the [News Category Dataset](https://www.kaggle.com/datasets/rmisra/news-category-dataset). The demo uses five of its categories.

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
