using System.Text;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;

namespace Butler.Bot.AWS;

public static class SecretsManagerConfigurationExtensions
{
    // Lambda's init phase is capped at 10 seconds, .NET start-up included.
    // Two 3 s attempts plus the retry backoff stay inside it.
    private static readonly AmazonSecretsManagerConfig ClientConfig = new()
    {
        Timeout = TimeSpan.FromSeconds(3),
        MaxErrorRetry = 1,
    };

    // Loads a Secrets Manager secret holding a JSON object as a configuration
    // source. Keys use ':' as the section separator ("TelegramApi:BotToken")
    // or nest as objects; values may be strings, numbers or booleans. The
    // source is added last, so its values override appsettings.json and
    // environment variables.
    public static async Task AddSecretsManagerAsync(this IConfigurationBuilder builder, string secretId)
    {
        using var client = new AmazonSecretsManagerClient(ClientConfig);

        var response = await client.GetSecretValueAsync(new GetSecretValueRequest { SecretId = secretId });

        builder.AddSecretJson(secretId, response.SecretString);
    }

    public static IConfigurationBuilder AddSecretJson(this IConfigurationBuilder builder, string secretId, string? secretString)
    {
        if (secretString is not { Length: > 0 })
        {
            throw new InvalidOperationException($"Secret {secretId} has no SecretString; it must hold a JSON object.");
        }

        return builder.AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(secretString)));
    }
}
