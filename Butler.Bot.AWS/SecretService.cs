using System.Security.Cryptography;
using System.Text;

namespace Butler.Bot.AWS;

public class SecretService
{
    private readonly TelegramApiOptions options;
    private ILogger<SecretService> logger;

    public SecretService(IOptions<TelegramApiOptions> options, ILogger<SecretService> logger)
    {
        this.options = options.Value;
        this.logger = logger;
    }

    public bool ValidateToken(string? token)
    {
        if (!options.SecretTokenValidation)
        {
            logger.LogInformation("Secret token validation if off");
            return true;
        }
        else if (Matches(token))
        {
            logger.LogInformation("Secret token is valid");
            return true;
        }
        else
        {
            logger.LogCritical("Secret token is invalid: {token}", token);
            return false;
        }
    }

    // Everything on the public function URL besides the webhook: install and uninstall
    // decide where Telegram delivers updates, and each health check makes Telegram and
    // DynamoDB calls. They always need the secret token: also when webhook validation
    // is off, and never when no token is configured.
    public bool ValidateAdminToken(string? token)
    {
        if (Matches(token))
        {
            return true;
        }

        logger.LogCritical("Admin request refused: secret token missing or invalid");
        return false;
    }

    private bool Matches(string? token)
    {
        return !string.IsNullOrEmpty(options.SecretToken)
            && token is not null
            && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(options.SecretToken), Encoding.UTF8.GetBytes(token));
    }
}

