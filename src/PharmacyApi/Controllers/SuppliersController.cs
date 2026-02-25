using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/suppliers")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class SuppliersController(SupplierService supplierService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<SupplierDto>>> GetSuppliers([FromQuery] bool includeInactive = true)
    {
        var items = await supplierService.GetSuppliersAsync(includeInactive);
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<SupplierDto>> CreateSupplier([FromBody] UpsertSupplierRequestDto request)
    {
        var (supplier, error) = await supplierService.CreateSupplierAsync(request);
        if (error is not null)
        {
            return BadRequestProblem(error);
        }

        return Created($"/api/suppliers/{supplier!.Id}", supplier);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SupplierDto>> UpdateSupplier(Guid id, [FromBody] UpsertSupplierRequestDto request)
    {
        var (supplier, error, notFound) = await supplierService.UpdateSupplierAsync(id, request);
        if (notFound)
        {
            return NotFound();
        }

        if (error is not null)
        {
            return BadRequestProblem(error);
        }

        return Ok(supplier);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSupplier(Guid id)
    {
        var deleted = await supplierService.SoftDeleteSupplierAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }

    private ActionResult BadRequestProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid supplier request",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
    }
}
