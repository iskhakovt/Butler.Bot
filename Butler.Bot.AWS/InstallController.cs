using Microsoft.AspNetCore.Http.Extensions;

namespace Butler.Bot.AWS;

[ApiController]
public class InstallController : ControllerBase
{
    private readonly IInstallService installService;
    private readonly SecretService secretService;

    public InstallController(IInstallService installService, SecretService secretService)
    {
        this.installService = installService;
        this.secretService = secretService;
    }

    // The webhook URL is built from the request's Host header, which the function URL
    // passes through from the caller, so only the token holder may install.
    [HttpPost]
    [Route("/install")]
    public async Task<ActionResult<InstallReportDto>> InstallAsync(string? componentFilter, [FromHeader(Name = "X-Telegram-Bot-Api-Secret-Token")] string? secretToken, CancellationToken cancellationToken)
    {
        if (!secretService.ValidateAdminToken(secretToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var context = ExecutionContextBuilder.CreateContext(Request);
        var filter = new ComponentFilter(componentFilter);

        var report = await installService.InstallAsync(context, filter, cancellationToken);
        
        return CreateResponse(report);
    }

    [HttpPost]
    [Route("/uninstall")]
    public async Task<ActionResult<InstallReportDto>> UninstallAsync(string? componentFilter, [FromHeader(Name = "X-Telegram-Bot-Api-Secret-Token")] string? secretToken, CancellationToken cancellationToken)
    {
        if (!secretService.ValidateAdminToken(secretToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        var context = ExecutionContextBuilder.CreateContext(Request);
        var filter = new ComponentFilter(componentFilter);

        var report = await installService.UninstallAsync(context, filter, cancellationToken);
        
        return CreateResponse(report);
    }

    private InstallReportDto CreateResponse(InstallReport report)
    {
        var response = new InstallReportDto();

        response.ButlerVersion = ButlerVersion.GetCurrent();
        response.Status = report.Status;

        foreach (var reportEntry in report.Entries)
        {
            var responseEntry = new InstallReportDto.Entry
            {
                Status = reportEntry.Value.Status,
                Description = reportEntry.Value.Description
            };

            response.Entries.Add(reportEntry.Key, responseEntry);
        }

        return response;
    }
}
