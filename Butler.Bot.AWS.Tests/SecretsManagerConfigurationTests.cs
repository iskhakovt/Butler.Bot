namespace Butler.Bot.AWS.Tests;

public class SecretsManagerConfigurationTests
{
    [Fact]
    public void SecretJson_BindsFlatNestedAndNonStringValues()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["TelegramApi:BotToken"] = "<BOT-TOKEN>",
                ["Butler:MinWoisLength"] = "120",
            })
            .AddSecretJson("test-secret", """
                {
                  "TelegramApi:BotToken": "123456:FROM_SECRET",
                  "TelegramApi:SecretTokenValidation": true,
                  "Butler": { "TargetGroupId": -1001234567890 }
                }
                """)
            .Build();

        var telegramApi = configuration.GetSection("TelegramApi").Get<TelegramApiOptions>()!;
        telegramApi.BotToken.Should().Be("123456:FROM_SECRET");
        telegramApi.SecretTokenValidation.Should().BeTrue();
        configuration.GetValue<long>("Butler:TargetGroupId").Should().Be(-1001234567890);
        configuration.GetValue<int>("Butler:MinWoisLength").Should().Be(120);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void SecretJson_WithoutSecretString_ThrowsNamingTheSecret(string? secretString)
    {
        var act = () => new ConfigurationBuilder().AddSecretJson("arn:aws:secretsmanager:eu-west-1:1:secret:bot", secretString);

        act.Should().Throw<InvalidOperationException>().WithMessage("*arn:aws:secretsmanager:eu-west-1:1:secret:bot*");
    }
}
