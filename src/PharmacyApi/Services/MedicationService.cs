using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Services;

public class MedicationService(PharmacyDbContext dbContext)
{
    public async Task<Medication?> GetMedicationForAdminAsync(int medicationId) =>
        await dbContext.Medications.FirstOrDefaultAsync(m => m.Id == medicationId);

    public async Task<bool> SupplierExistsAsync(Guid supplierId) =>
        await dbContext.Suppliers.AsNoTracking().AnyAsync(s => s.Id == supplierId);

    public async Task<IReadOnlyCollection<MedicationStockMovementDto>> GetMedicationMovementsAsync(int medicationId)
    {
        var medicationExists = await dbContext.Medications.AsNoTracking().AnyAsync(m => m.Id == medicationId);
        if (!medicationExists)
        {
            return [];
        }

        var items = await dbContext.StockMovements
            .AsNoTracking()
            .Where(m => m.MedicationId == medicationId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new MedicationStockMovementDto(
                m.Id,
                m.CreatedAt,
                m.Type.ToString(),
                m.Quantity,
                m.CreatedByUser != null
                    ? (m.CreatedByUser.Email ?? m.CreatedByUser.UserName ?? m.CreatedByUserId)
                    : m.CreatedByUserId,
                m.Notes))
            .ToListAsync();

        return items;
    }

    public async Task<MedicationStockUpdateResult> UpdateStockAsync(
        int medicationId,
        int quantityDelta,
        StockMovementType movementType,
        string userId,
        Guid? referenceId = null,
        string? notes = null,
        bool saveChanges = true)
    {
        var medication = await dbContext.Medications.FirstOrDefaultAsync(m => m.Id == medicationId);
        if (medication is null)
        {
            return MedicationStockUpdateResult.NotFound();
        }

        var nextStock = medication.StockQuantity + quantityDelta;
        if (nextStock < 0)
        {
            return MedicationStockUpdateResult.Invalid($"Stock for medication {medicationId} cannot go below 0.");
        }

        medication.StockQuantity = nextStock;

        dbContext.StockMovements.Add(new StockMovement
        {
            Id = Guid.NewGuid(),
            MedicationId = medicationId,
            Quantity = quantityDelta,
            Type = movementType,
            ReferenceId = referenceId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = userId
        });

        if (saveChanges)
        {
            await dbContext.SaveChangesAsync();
        }

        return MedicationStockUpdateResult.Success(medication.StockQuantity);
    }

    public async Task<MedicationStockAdjustmentResult> AdjustStockAsync(
        int medicationId,
        int quantity,
        string userId,
        string? notes)
    {
        if (quantity == 0)
        {
            return MedicationStockAdjustmentResult.Invalid("Adjustment quantity cannot be 0.");
        }

        var result = await UpdateStockAsync(
            medicationId,
            quantity,
            StockMovementType.Adjustment,
            userId,
            referenceId: null,
            notes: notes,
            saveChanges: true);

        return result.Status switch
        {
            MedicationStockUpdateStatus.NotFound => MedicationStockAdjustmentResult.NotFound(),
            MedicationStockUpdateStatus.Invalid => MedicationStockAdjustmentResult.Invalid(result.ErrorMessage ?? "Invalid stock adjustment."),
            _ => MedicationStockAdjustmentResult.Success(result.NewStockQuantity)
        };
    }
}

public enum MedicationStockUpdateStatus
{
    Success,
    NotFound,
    Invalid
}

public record MedicationStockUpdateResult(MedicationStockUpdateStatus Status, int? NewStockQuantity, string? ErrorMessage)
{
    public static MedicationStockUpdateResult Success(int newStock) => new(MedicationStockUpdateStatus.Success, newStock, null);
    public static MedicationStockUpdateResult NotFound() => new(MedicationStockUpdateStatus.NotFound, null, null);
    public static MedicationStockUpdateResult Invalid(string error) => new(MedicationStockUpdateStatus.Invalid, null, error);
}

public record MedicationStockAdjustmentResult(MedicationStockUpdateStatus Status, int? NewStockQuantity, string? ErrorMessage)
{
    public static MedicationStockAdjustmentResult Success(int? newStock) => new(MedicationStockUpdateStatus.Success, newStock, null);
    public static MedicationStockAdjustmentResult NotFound() => new(MedicationStockUpdateStatus.NotFound, null, null);
    public static MedicationStockAdjustmentResult Invalid(string error) => new(MedicationStockUpdateStatus.Invalid, null, error);
}
