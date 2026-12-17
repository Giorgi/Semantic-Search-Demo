using ElBruno.LocalEmbeddings.EmbeddingGemma;
using ElBruno.LocalEmbeddings.EmbeddingGemma.Options;
using Microsoft.Extensions.AI;

namespace SemanticSearchDemo;

static class Embeddings
{
    // Must match the model. After changing the model, add a migration and embed all the data again.
    public const int Dimensions = 768;

    // Runs EmbeddingGemma 2 inside the application. The first call downloads the model (about 170 MB).
    public static async Task<IEmbeddingGenerator<string, Embedding<float>>> CreateGenerator() =>
        await EmbeddingGemmaEmbeddingGenerator.CreateAsync(new EmbeddingGemmaOptions
        {
            OutputDimensions = Dimensions,
            UseParallelExecution = false
        });

    // To use OpenAI instead, set Dimensions to 1536, remove the prefixes below and return:
    // new OpenAIClient(Settings.OpenAIKey).GetEmbeddingClient("text-embedding-3-small").AsIEmbeddingGenerator()

    // EmbeddingGemma expects different prefixes for the stored texts and for the queries.
    public static string ForDocument(string text) => EmbeddingGemmaPrompts.CreateDocument(text);

    public static string ForQuery(string text) => EmbeddingGemmaPrompts.CreateSearchQuery(text);
}
