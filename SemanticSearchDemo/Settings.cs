using Microsoft.Extensions.Configuration;

namespace SemanticSearchDemo;

static class Settings
{
    private static readonly IConfiguration Configuration = new ConfigurationBuilder()
        .AddUserSecrets(typeof(Settings).Assembly)
        .Build();

    public static string ConnectionString => Required("ConnectionStrings:Postgres");

    public static string OpenAIKey => Required("OpenAI:ApiKey");

    private static string Required(string key) => Configuration[key]
        ?? throw new InvalidOperationException($"Setting '{key}' is missing. Add it with: dotnet user-secrets set \"{key}\" \"<value>\"");
}
