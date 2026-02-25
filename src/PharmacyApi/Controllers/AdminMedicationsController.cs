using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using PharmacyApi.Auth;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/admin/medications")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class AdminMedicationsController(
    PharmacyDbContext dbContext,
    MedicationService medicationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<AdminMedicationDto>>> GetMedications(
        [FromQuery] string? query,
        [FromQuery] bool includeDeleted = false)
    {
        var medicationsQuery = dbContext.Medications.AsNoTracking();

        if (!includeDeleted)
        {
            medicationsQuery = medicationsQuery.Where(m => !m.IsDeleted);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalizedQuery = query.Trim().ToLower();
            medicationsQuery = medicationsQuery.Where(m =>
                m.Code.ToLower().Contains(normalizedQuery) ||
                m.Name.ToLower().Contains(normalizedQuery));
        }

        var items = await medicationsQuery
            .OrderBy(m => m.IsDeleted)
            .ThenBy(m => m.Name)
            .ThenBy(m => m.Code)
            .Select(m => new AdminMedicationDto(
                m.Id,
                m.Code,
                m.Name,
                m.Description,
                m.Indications,
                m.ImageUrl,
                m.StockQuantity,
                m.MinimumStockLevel,
                m.IsDeleted,
                m.SupplierId,
                m.Supplier != null ? m.Supplier.Name : null))
            .ToListAsync();

        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<AdminMedicationDto>> CreateMedication([FromBody] AdminUpsertMedicationRequestDto request)
    {
        var normalizedCode = request.Code.Trim();
        var normalizedName = request.Name.Trim();
        var normalizedDescription = request.Description.Trim();
        var normalizedIndications = request.Indications.Trim();
        var normalizedImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();

        var validationProblem = ValidateMedicationPayload(request, normalizedCode, normalizedName, normalizedDescription, normalizedIndications);
        if (validationProblem is not null)
        {
            return validationProblem;
        }

        var duplicateExists = await dbContext.Medications
            .AnyAsync(m => m.Code.ToLower() == normalizedCode.ToLower());
        if (duplicateExists)
        {
            return ConflictProblem("Medication code already exists.");
        }

        if (request.SupplierId.HasValue && !await medicationService.SupplierExistsAsync(request.SupplierId.Value))
        {
            return BadRequestProblem("Supplier does not exist.");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequestProblem("Authenticated user id could not be resolved.");
        }

        var medication = new Medication
        {
            Code = normalizedCode,
            Name = normalizedName,
            Description = normalizedDescription,
            Indications = normalizedIndications,
            ImageUrl = normalizedImageUrl,
            StockQuantity = 0,
            MinimumStockLevel = request.MinimumStockLevel,
            IsDeleted = false,
            SupplierId = request.SupplierId
        };

        dbContext.Medications.Add(medication);
        await dbContext.SaveChangesAsync();

        if (request.StockQuantity != 0)
        {
            var stockResult = await medicationService.UpdateStockAsync(
                medication.Id,
                request.StockQuantity,
                StockMovementType.Adjustment,
                userId,
                notes: "Initial stock on medication creation.");

            if (stockResult.Status != MedicationStockUpdateStatus.Success)
            {
                return BadRequestProblem(stockResult.ErrorMessage ?? "Unable to set initial stock.");
            }
        }

        await dbContext.Entry(medication).Reference(m => m.Supplier).LoadAsync();

        return Created($"/api/admin/medications/{medication.Id}", MapDto(medication));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdminMedicationDto>> UpdateMedication(int id, [FromBody] AdminUpsertMedicationRequestDto request)
    {
        var medication = await dbContext.Medications.FirstOrDefaultAsync(m => m.Id == id);
        if (medication is null)
        {
            return NotFound();
        }

        var normalizedCode = request.Code.Trim();
        var normalizedName = request.Name.Trim();
        var normalizedDescription = request.Description.Trim();
        var normalizedIndications = request.Indications.Trim();
        var normalizedImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();

        var validationProblem = ValidateMedicationPayload(request, normalizedCode, normalizedName, normalizedDescription, normalizedIndications);
        if (validationProblem is not null)
        {
            return validationProblem;
        }

        var duplicateExists = await dbContext.Medications
            .AnyAsync(m => m.Id != id && m.Code.ToLower() == normalizedCode.ToLower());
        if (duplicateExists)
        {
            return ConflictProblem("Medication code already exists.");
        }

        if (request.SupplierId.HasValue && !await medicationService.SupplierExistsAsync(request.SupplierId.Value))
        {
            return BadRequestProblem("Supplier does not exist.");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return BadRequestProblem("Authenticated user id could not be resolved.");
        }

        medication.Code = normalizedCode;
        medication.Name = normalizedName;
        medication.Description = normalizedDescription;
        medication.Indications = normalizedIndications;
        medication.ImageUrl = normalizedImageUrl;
        medication.MinimumStockLevel = request.MinimumStockLevel;
        medication.SupplierId = request.SupplierId;

        var stockDelta = request.StockQuantity - medication.StockQuantity;

        await dbContext.SaveChangesAsync();

        if (stockDelta != 0)
        {
            var stockResult = await medicationService.UpdateStockAsync(
                medication.Id,
                stockDelta,
                StockMovementType.Adjustment,
                userId,
                notes: "Stock changed from medication update.");

            if (stockResult.Status != MedicationStockUpdateStatus.Success)
            {
                return BadRequestProblem(stockResult.ErrorMessage ?? "Unable to update stock.");
            }

            await dbContext.Entry(medication).ReloadAsync();
        }

        await dbContext.Entry(medication).Reference(m => m.Supplier).LoadAsync();

        return Ok(MapDto(medication));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> SoftDeleteMedication(int id)
    {
        var medication = await dbContext.Medications.FirstOrDefaultAsync(m => m.Id == id);
        if (medication is null)
        {
            return NotFound();
        }

        if (!medication.IsDeleted)
        {
            medication.IsDeleted = true;
            await dbContext.SaveChangesAsync();
        }

        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<ActionResult<AdminMedicationDto>> RestoreMedication(int id)
    {
        var medication = await dbContext.Medications.FirstOrDefaultAsync(m => m.Id == id);
        if (medication is null)
        {
            return NotFound();
        }

        if (medication.IsDeleted)
        {
            medication.IsDeleted = false;
            await dbContext.SaveChangesAsync();
        }

        return Ok(MapDto(medication));
    }

    private static AdminMedicationDto MapDto(Medication medication) =>
        new(
            medication.Id,
            medication.Code,
            medication.Name,
            medication.Description,
            medication.Indications,
            medication.ImageUrl,
            medication.StockQuantity,
            medication.MinimumStockLevel,
            medication.IsDeleted,
            medication.SupplierId,
            medication.Supplier?.Name);

    private ActionResult? ValidateMedicationPayload(
        AdminUpsertMedicationRequestDto request,
        string code,
        string name,
        string description,
        string indications)
    {
        if (string.IsNullOrWhiteSpace(code) ||
            string.IsNullOrWhiteSpace(name) ||
            string.IsNullOrWhiteSpace(description) ||
            string.IsNullOrWhiteSpace(indications))
        {
            return BadRequestProblem("Code, name, description, and indications are required.");
        }

        if (request.StockQuantity < 0)
        {
            return BadRequestProblem("StockQuantity must be greater than or equal to 0.");
        }

        if (request.MinimumStockLevel < 0)
        {
            return BadRequestProblem("MinimumStockLevel must be greater than or equal to 0.");
        }

        return null;
    }

    private ActionResult BadRequestProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid medication request",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
    }

    private ActionResult ConflictProblem(string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Medication conflict",
            Detail = detail
        };

        return new ObjectResult(problem) { StatusCode = StatusCodes.Status409Conflict };
    }
}
