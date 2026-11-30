using Microsoft.AspNetCore.Http.Extensions;

namespace Butler.Bot.AWS;

[ApiController]
public class HealthCheckController : ControllerBase
{
    private readonly IHealthCheckService healthCheckService;
    private readonly SecretService secretService;

    public HealthCheckController(IHealthCheckService healthCheckService, SecretService secretService)
    {
        this.healthCheckService = healthCheckService;
        this.secretService = secretService;
    }

    [HttpGet]
    [Route("/health")]
    public async Task<ActionResult<HealthCheckReportDto>> CheckHealthAsync(string? componentFilter, [FromHeader(Name = "X-Telegram-Bot-Api-Secret-Token")] string? secretToken, CancellationToken cancellationToken)
    {
        if (!secretService.ValidateAdminToken(secretToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var context = ExecutionContextBuilder.CreateContext(Request);
        var fileter = new ComponentFilter(componentFilter);

        var report = await healthCheckService.CheckHealthAsync(context, fileter, cancellationToken);
        
        return CreateResponse(report);
    }

    private HealthCheckReportDto CreateResponse(HealthCheckReport report)
    {
        var response = new HealthCheckReportDto();

        response.ButlerVersion = ButlerVersion.GetCurrent();
        response.Status = report.Status;

        foreach (var reportEntry in report.Entries)
        {
            var responseEntry = new HealthCheckReportDto.Entry
            {
                Status = reportEntry.Value.Status,
                Description = reportEntry.Value.Description
            };

            response.Entries.Add(reportEntry.Key, responseEntry);
        }

        return response;
    }
}
