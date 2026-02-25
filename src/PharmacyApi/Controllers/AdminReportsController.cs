using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/admin/reports")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class AdminReportsController(StorageReportsService reportsService) : ControllerBase
{
    [HttpGet("range")]
    public async Task<ActionResult<AdminRangeReportDto>> GetRangeReport([FromQuery] DateOnly from, [FromQuery] DateOnly to)
    {
        if (to < from)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid date range",
                Detail = "'to' must be greater than or equal to 'from'. Dates are interpreted as UTC calendar dates."
            };

            return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
        }

        var report = await reportsService.GetRangeReportUtcAsync(from, to);
        return Ok(report);
    }
}
