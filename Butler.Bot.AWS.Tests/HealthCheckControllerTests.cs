using System.Net;

namespace Butler.Bot.AWS.Tests;

public class HealthCheckControllerTests : IClassFixture<ButlerApplicationFactory>
{
    private readonly ButlerApplicationFactory factory;

    public HealthCheckControllerTests(ButlerApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task HealthCheckController_CheckHealth_All()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.GetAsync("/health");

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<HealthCheckReportDto>();

        report.Status.Should().Be(HealthStatus.Healthy);
        report.Entries.Count.Should().Be(2);
    }

    [Fact]
    public async Task HealthCheckController_CheckHealth_Component()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.GetAsync("/health?componentFilter=Component1");

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<HealthCheckReportDto>();

        report.Status.Should().Be(HealthStatus.Healthy);
        report.Entries.Count.Should().Be(1);
    }

    [Fact]
    public async Task HealthCheckController_WithoutSecretToken_IsForbidden()
    {
        var client = factory.CreateClient();

        var result = await client.GetAsync("/health");

        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task HealthCheckController_WithWrongSecretToken_IsForbidden()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", "WRONG_TOKEN");

        var result = await client.GetAsync("/health");

        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private HttpClient CreateAdminClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", factory.TelegramApiOptions.SecretToken);
        return client;
    }
}
