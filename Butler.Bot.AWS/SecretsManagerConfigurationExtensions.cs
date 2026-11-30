using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using System.Text.Json;

namespace Butler.Bot.AWS;

public static class SecretsManagerConfigurationExtensions
{
    public static async Task AddSecretsManagerAsync(this IConfigurationBuilder builder, string secretArn)
    {
        using var client = new AmazonSecretsManagerClient();

        var response = await client.GetSecretValueAsync(new GetSecretValueRequest { SecretId = secretArn });

        var secrets = JsonSerializer.Deserialize<Dictionary<string, string>>(response.SecretString!)
            ?? throw new InvalidOperationException($"Failed to deserialize secret {secretArn}");

        builder.AddInMemoryCollection(secrets!);
    }
}
