using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Auth;
using PharmacyApi.Data;
using PharmacyApi.Dtos;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = IdentitySeedService.PharmacistRole)]
public class MedicationsController(PharmacyDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResultDto<MedicationListItemDto>>> GetMedications(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 ? 10 : Math.Min(pageSize, 100);

        var medicationsQuery = dbContext.Medications
            .AsNoTracking()
            .Where(m => !m.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var normalizedQuery = query.Trim().ToLower();
            medicationsQuery = medicationsQuery.Where(m =>
                m.Code.ToLower().Contains(normalizedQuery) ||
                m.Name.ToLower().Contains(normalizedQuery));
        }

        var totalCount = await medicationsQuery.CountAsync();
        var items = await medicationsQuery
            .OrderBy(m => m.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MedicationListItemDto(
                m.Id,
                m.Code,
                m.Name,
                m.ImageUrl,
                m.StockQuantity,
                m.MinimumStockLevel))
            .ToListAsync();

        return Ok(new PagedResultDto<MedicationListItemDto>(items, page, pageSize, totalCount));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MedicationDetailDto>> GetMedicationById(int id)
    {
        var medication = await dbContext.Medications
            .AsNoTracking()
            .Where(m => !m.IsDeleted)
            .Where(m => m.Id == id)
            .Select(m => new MedicationDetailDto(
                m.Id,
                m.Code,
                m.Name,
                m.Description,
                m.Indications,
                m.ImageUrl,
                m.StockQuantity,
                m.MinimumStockLevel))
            .FirstOrDefaultAsync();

        if (medication is null)
        {
            return NotFound();
        }

        return Ok(medication);
    }
}
