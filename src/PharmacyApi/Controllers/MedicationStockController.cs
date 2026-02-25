using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/medications/{id:int}")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class MedicationStockController(MedicationService medicationService) : ControllerBase
{
    [HttpGet("movements")]
    public async Task<ActionResult<IReadOnlyCollection<MedicationStockMovementDto>>> GetMovements(int id)
    {
        var items = await medicationService.GetMedicationMovementsAsync(id);
        return Ok(items);
    }

    [HttpPost("adjust")]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] AdjustMedicationStockRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user id could not be resolved.");
        }

        var result = await medicationService.AdjustStockAsync(id, request.Quantity, userId, request.Notes);
        return result.Status switch
        {
            MedicationStockUpdateStatus.NotFound => ProblemResponse(StatusCodes.Status404NotFound, "Medication not found", $"Medication {id} was not found."),
            MedicationStockUpdateStatus.Invalid => ProblemResponse(StatusCodes.Status400BadRequest, "Invalid stock adjustment", result.ErrorMessage ?? "Invalid stock adjustment."),
            _ => Ok(new { medicationId = id, stockQuantity = result.NewStockQuantity })
        };
    }

    private ActionResult ProblemResponse(int statusCode, string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
