using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Services;

public class PurchaseOrderService(
    PharmacyDbContext dbContext,
    MedicationService medicationService)
{
    public async Task<IReadOnlyCollection<PurchaseOrderDto>> GetPurchaseOrdersAsync()
    {
        var orders = await dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.CreatedByUser)
            .Include(po => po.Items)
            .ThenInclude(i => i.Medication)
            .OrderByDescending(po => po.CreatedAt)
            .ToListAsync();

        return orders.Select(MapDto).ToList();
    }

    public async Task<PurchaseOrderActionResult> CreatePurchaseOrderAsync(CreatePurchaseOrderRequestDto request, string createdByUserId)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            return PurchaseOrderActionResult.Invalid("At least one item is required.");
        }

        var supplier = await dbContext.Suppliers
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.SupplierId && s.IsActive);
        if (supplier is null)
        {
            return PurchaseOrderActionResult.Invalid("Supplier was not found or is inactive.");
        }

        var normalizedItems = request.Items
            .Where(i => i.Quantity > 0)
            .GroupBy(i => i.MedicationId)
            .Select(g => new { MedicationId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (normalizedItems.Count == 0)
        {
            return PurchaseOrderActionResult.Invalid("At least one valid item is required.");
        }

        var medicationIds = normalizedItems.Select(i => i.MedicationId).ToList();
        var medications = await dbContext.Medications
            .AsNoTracking()
            .Where(m => !m.IsDeleted && medicationIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        var missingIds = medicationIds.Where(id => !medications.ContainsKey(id)).ToList();
        if (missingIds.Count > 0)
        {
            return PurchaseOrderActionResult.Invalid($"Medication(s) not found: {string.Join(", ", missingIds)}.");
        }

        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            SupplierId = request.SupplierId,
            CreatedAt = DateTime.UtcNow,
            Status = PurchaseOrderStatus.Pending,
            CreatedByUserId = createdByUserId,
            Items = normalizedItems.Select(item => new PurchaseOrderItem
            {
                Id = Guid.NewGuid(),
                MedicationId = item.MedicationId,
                Quantity = item.Quantity
            }).ToList()
        };

        dbContext.PurchaseOrders.Add(order);
        await dbContext.SaveChangesAsync();

        var created = await dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(po => po.Supplier)
            .Include(po => po.CreatedByUser)
            .Include(po => po.Items)
            .ThenInclude(i => i.Medication)
            .FirstAsync(po => po.Id == order.Id);

        return PurchaseOrderActionResult.Success(MapDto(created));
    }

    public async Task<PurchaseOrderActionResult> ReceivePurchaseOrderAsync(Guid id, string userId)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var order = await dbContext.PurchaseOrders
            .Include(po => po.Supplier)
            .Include(po => po.CreatedByUser)
            .Include(po => po.Items)
            .ThenInclude(i => i.Medication)
            .FirstOrDefaultAsync(po => po.Id == id);

        if (order is null)
        {
            return PurchaseOrderActionResult.NotFound();
        }

        if (order.Status != PurchaseOrderStatus.Pending)
        {
            return PurchaseOrderActionResult.Invalid("Only pending purchase orders can be received.");
        }

        foreach (var item in order.Items)
        {
            var updateResult = await medicationService.UpdateStockAsync(
                item.MedicationId,
                item.Quantity,
                StockMovementType.Purchase,
                userId,
                referenceId: order.Id,
                notes: $"Purchase order {order.Id} received.",
                saveChanges: false);

            if (updateResult.Status != MedicationStockUpdateStatus.Success)
            {
                return PurchaseOrderActionResult.Invalid(updateResult.ErrorMessage ?? "Failed to update medication stock.");
            }
        }

        order.Status = PurchaseOrderStatus.Received;

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        return PurchaseOrderActionResult.Success(MapDto(order));
    }

    public async Task<PurchaseOrderActionResult> CancelPurchaseOrderAsync(Guid id)
    {
        var order = await dbContext.PurchaseOrders
            .Include(po => po.Supplier)
            .Include(po => po.CreatedByUser)
            .Include(po => po.Items)
            .ThenInclude(i => i.Medication)
            .FirstOrDefaultAsync(po => po.Id == id);

        if (order is null)
        {
            return PurchaseOrderActionResult.NotFound();
        }

        if (order.Status != PurchaseOrderStatus.Pending)
        {
            return PurchaseOrderActionResult.Invalid("Only pending purchase orders can be cancelled.");
        }

        order.Status = PurchaseOrderStatus.Cancelled;
        await dbContext.SaveChangesAsync();
        return PurchaseOrderActionResult.Success(MapDto(order));
    }

    private static PurchaseOrderDto MapDto(PurchaseOrder order) =>
        new(
            order.Id,
            order.SupplierId,
            order.Supplier?.Name ?? string.Empty,
            order.CreatedAt,
            order.Status.ToString(),
            order.CreatedByUser?.Email ?? order.CreatedByUser?.UserName ?? order.CreatedByUserId,
            order.Items
                .OrderBy(i => i.Medication.Name)
                .Select(i => new PurchaseOrderItemDto(
                    i.Id,
                    i.MedicationId,
                    i.Medication.Code,
                    i.Medication.Name,
                    i.Quantity))
                .ToList());
}

public enum PurchaseOrderActionStatus
{
    Success,
    NotFound,
    Invalid
}

public record PurchaseOrderActionResult(PurchaseOrderActionStatus Status, PurchaseOrderDto? PurchaseOrder, string? ErrorMessage)
{
    public static PurchaseOrderActionResult Success(PurchaseOrderDto dto) => new(PurchaseOrderActionStatus.Success, dto, null);
    public static PurchaseOrderActionResult NotFound() => new(PurchaseOrderActionStatus.NotFound, null, null);
    public static PurchaseOrderActionResult Invalid(string error) => new(PurchaseOrderActionStatus.Invalid, null, error);
}
