using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

namespace SemanticSearchDemo;

static class Embeddings
{
    // Must match the model. After changing the model, add a migration and embed all the data again.
    public const int Dimensions = 1536;

    public static IEmbeddingGenerator<string, Embedding<float>> CreateGenerator() => OpenAI();

    private static IEmbeddingGenerator<string, Embedding<float>> OpenAI() =>
        new OpenAIClient(Settings.OpenAIKey)
            .GetEmbeddingClient("text-embedding-3-small")
            .AsIEmbeddingGenerator();

    // Runs locally and returns 1024 dimensions.
    private static IEmbeddingGenerator<string, Embedding<float>> Ollama() =>
        new OllamaApiClient(new Uri("http://localhost:11434"), "snowflake-arctic-embed2");
}
