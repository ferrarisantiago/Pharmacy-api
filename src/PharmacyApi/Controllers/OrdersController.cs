using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(PharmacyDbContext dbContext) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderDto>> CreateOrder([FromBody] CreateOrderRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return BadRequest(new { message = "customerName is required." });
        }

        var normalizedItems = request.Items
            .GroupBy(i => i.MedicationId)
            .Select(g => new { MedicationId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var medicationIds = normalizedItems.Select(i => i.MedicationId).Distinct().ToList();
        var medications = await dbContext.Medications
            .Where(m => medicationIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        var validationErrors = new List<string>();

        foreach (var item in normalizedItems)
        {
            if (!medications.TryGetValue(item.MedicationId, out var medication))
            {
                validationErrors.Add($"Medication with id {item.MedicationId} does not exist.");
                continue;
            }

            if (item.Quantity <= 0)
            {
                validationErrors.Add($"Quantity for medication id {item.MedicationId} must be greater than 0.");
                continue;
            }

            if (medication.StockQuantity < item.Quantity)
            {
                validationErrors.Add(
                    $"Insufficient stock for medication id {item.MedicationId}. Requested {item.Quantity}, available {medication.StockQuantity}.");
            }
        }

        if (validationErrors.Count > 0)
        {
            return BadRequest(new { message = "Order validation failed.", errors = validationErrors });
        }

        var order = new Order
        {
            CustomerName = request.CustomerName.Trim(),
            Status = "Pending",
            CreatedAtUtc = DateTime.UtcNow,
            Items = normalizedItems.Select(item => new OrderItem
            {
                MedicationId = item.MedicationId,
                Quantity = item.Quantity
            }).ToList()
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        var response = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(oi => oi.Medication)
            .Where(o => o.Id == order.Id)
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
            .FirstAsync();

        return CreatedAtAction(nameof(GetOrderById), new { id = response.Id }, response);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetOrderById(int id)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .ThenInclude(oi => oi.Medication)
            .Where(o => o.Id == id)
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
            .FirstOrDefaultAsync();

        if (order is null)
        {
            return NotFound(new { message = $"Order with id {id} was not found." });
        }

        return Ok(order);
    }
}
