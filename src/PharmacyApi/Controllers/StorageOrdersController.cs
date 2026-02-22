using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/storage/orders")]
public class StorageOrdersController(PharmacyDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<OrderDto>>> GetOrders([FromQuery] string status = "Pending")
    {
        var normalizedStatus = status.Trim();
        if (string.IsNullOrWhiteSpace(normalizedStatus))
        {
            return BadRequest(new { message = "status query parameter is required." });
        }

        var orders = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(oi => oi.Medication)
            .Where(o => o.Status.ToLower() == normalizedStatus.ToLower())
            .OrderBy(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.CustomerName,
                o.Status,
                o.CreatedAtUtc,
                o.DeliveredAtUtc,
                o.Items
                    .Select(oi => new OrderItemDto(
                        oi.MedicationId,
                        oi.Medication.Code,
                        oi.Medication.Name,
                        oi.Quantity))
                    .ToList()))
            .ToListAsync();

        return Ok(orders);
    }

    [HttpPost("{id:int}/deliver")]
    public async Task<ActionResult<OrderDto>> DeliverOrder(int id)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var order = await dbContext.Orders
            .Include(o => o.Items)
            .ThenInclude(oi => oi.Medication)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            return NotFound(new { message = $"Order with id {id} was not found." });
        }

        if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new { message = $"Order {id} is in '{order.Status}' status and cannot be delivered." });
        }

        foreach (var item in order.Items)
        {
            if (item.Medication.StockQuantity < item.Quantity)
            {
                return Conflict(new
                {
                    message =
                        $"Stock changed for medication {item.MedicationId} ({item.Medication.Name}). Requested {item.Quantity}, available {item.Medication.StockQuantity}."
                });
            }
        }

        foreach (var item in order.Items)
        {
            item.Medication.StockQuantity -= item.Quantity;
        }

        order.Status = "Delivered";
        order.DeliveredAtUtc = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        var response = new OrderDto(
            order.Id,
            order.CustomerName,
            order.Status,
            order.CreatedAtUtc,
            order.DeliveredAtUtc,
            order.Items.Select(oi => new OrderItemDto(
                oi.MedicationId,
                oi.Medication.Code,
                oi.Medication.Name,
                oi.Quantity)).ToList());

        return Ok(response);
    }
}
