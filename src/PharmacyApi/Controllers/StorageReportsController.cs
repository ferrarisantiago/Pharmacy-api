using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/storage/reports")]
[Authorize(Roles = IdentitySeedService.StorageRole + "," + IdentitySeedService.SupervisorRole)]
public class StorageReportsController(StorageReportsService reportsService) : ControllerBase
{
    [HttpGet("today")]
    public async Task<ActionResult<StorageTodayReportDto>> GetTodayReport()
    {
        var report = await reportsService.GetTodayReportUtcAsync();
        return Ok(report);
    }
}
