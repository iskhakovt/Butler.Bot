using System.Net;

namespace Butler.Bot.AWS.Tests;

public class InstallControllerTests : IClassFixture<ButlerApplicationFactory>
{
    private readonly ButlerApplicationFactory factory;

    public InstallControllerTests(ButlerApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task InstallController_Install_All()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.PostAsync("/install", null);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<InstallReportDto>();

        report.Status.Should().Be(InstallStatus.Ok);
        report.Entries.Count.Should().Be(2);
    }

    [Fact]
    public async Task InstallController_Install_Component()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.PostAsync("/install?componentFilter=Component3", null);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<InstallReportDto>();
        report.Entries.Count.Should().Be(1);
    }

    [Fact]
    public async Task InstallController_Uninstall_All()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.PostAsync("/uninstall", null);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<InstallReportDto>();
        report.Entries.Count.Should().Be(2);
    }

    [Fact]
    public async Task InstallController_Uninstall_Component()
    {
        // Arrange
        var client = CreateAdminClient();

        // Act
        var result = await client.PostAsync("/uninstall?componentFilter=Component3", null);

        // Assert
        result.StatusCode.Should().Be(HttpStatusCode.OK);

        var report = await result.Content.ReadAsJsonAsync<InstallReportDto>();

        report.Status.Should().Be(InstallStatus.Ok);
        report.Entries.Count.Should().Be(1);
    }

    [Theory]
    [InlineData("/install")]
    [InlineData("/uninstall")]
    public async Task InstallController_WithoutSecretToken_IsForbidden(string path)
    {
        var client = factory.CreateClient();

        var result = await client.PostAsync(path, null);

        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData("/install")]
    [InlineData("/uninstall")]
    public async Task InstallController_WithWrongSecretToken_IsForbidden(string path)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", "WRONG_TOKEN");

        var result = await client.PostAsync(path, null);

        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // A link preview or a browser prefetch must not be able to change the webhook.
    [Theory]
    [InlineData("/install")]
    [InlineData("/uninstall")]
    public async Task InstallController_Get_IsNotAllowed(string path)
    {
        var client = CreateAdminClient();

        var result = await client.GetAsync(path);

        result.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    // Webhook validation off and no token configured must not leave install open.
    [Theory]
    [InlineData("/install")]
    [InlineData("/uninstall")]
    public async Task InstallController_WithoutConfiguredSecretToken_IsForbidden(string path)
    {
        var client = factory
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.Configure<TelegramApiOptions>(options =>
                {
                    options.SecretToken = string.Empty;
                    options.SecretTokenValidation = false;
                })))
            .CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", string.Empty);

        var result = await client.PostAsync(path, null);

        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // The shipped default must not be a token anyone can send: appsettings.json is public.
    [Fact]
    public void DefaultConfiguration_HasNoSecretToken()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .Build();

        configuration["TelegramApi:SecretToken"].Should().BeEmpty();
    }

    private HttpClient CreateAdminClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Telegram-Bot-Api-Secret-Token", factory.TelegramApiOptions.SecretToken);
        return client;
    }
}
