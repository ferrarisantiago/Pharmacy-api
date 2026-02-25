using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Auth;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = IdentitySeedService.PharmacistRole)]
public class OrdersController(PharmacyDbContext dbContext) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderDetailsDto>> CreateOrder([FromBody] CreateOrderRequestDto request)
    {
        var customerName = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user email could not be resolved.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid request", "At least one order item is required.");
        }

        var normalizedItems = request.Items
            .GroupBy(i => i.MedicationId)
            .Select(g => new { MedicationId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        var validationErrors = new List<string>();
        foreach (var item in normalizedItems)
        {
            if (item.Quantity <= 0)
            {
                validationErrors.Add($"Quantity for medication id {item.MedicationId} must be greater than 0.");
            }
        }

        var medicationIds = normalizedItems.Select(i => i.MedicationId).Distinct().ToList();
        var medications = await dbContext.Medications
            .Where(m => !m.IsDeleted && medicationIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        foreach (var item in normalizedItems)
        {
            if (!medications.TryGetValue(item.MedicationId, out var medication))
            {
                validationErrors.Add($"Medication with id {item.MedicationId} does not exist.");
                continue;
            }

            if (item.Quantity > 0 && medication.StockQuantity < item.Quantity)
            {
                validationErrors.Add(
                    $"Insufficient stock for medication id {item.MedicationId}. Requested {item.Quantity}, available {medication.StockQuantity}.");
            }
        }

        if (validationErrors.Count > 0)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Order validation failed",
                Detail = "One or more order items are invalid."
            };
            problem.Extensions["errors"] = validationErrors;
            return new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
        }

        var order = new Order
        {
            CustomerName = customerName,
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Items = normalizedItems.Select(item =>
            {
                var medication = medications[item.MedicationId];
                return new OrderItem
                {
                    MedicationId = item.MedicationId,
                    Quantity = item.Quantity,
                    MedicationNameSnapshot = medication.Name,
                    MedicationCodeSnapshot = medication.Code
                };
            }).ToList()
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, MapOrderDetails(order));
    }

    [HttpGet("my")]
    public async Task<ActionResult<IReadOnlyCollection<OrderSummaryDto>>> GetMyOrders()
    {
        var customerName = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(customerName))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user email could not be resolved.");
        }

        var orders = await dbContext.Orders
            .AsNoTracking()
            .Where(o => o.CustomerName.ToLower() == customerName.ToLower())
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryDto(
                o.Id,
                o.CustomerName,
                o.Status.ToString(),
                o.CreatedAt,
                o.DeliveredAt,
                o.CancelledAt,
                o.Items.Count,
                o.Items.Sum(i => i.Quantity)))
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailsDto>> GetOrderById(int id)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            return ProblemResponse(StatusCodes.Status404NotFound, "Order not found", $"Order with id {id} was not found.");
        }

        return Ok(MapOrderDetails(order));
    }

    private static OrderDetailsDto MapOrderDetails(Order order) =>
        new(
            order.Id,
            order.CustomerName,
            order.Status.ToString(),
            order.CreatedAt,
            order.DeliveredAt,
            order.CancelledAt,
            order.CancelledReason,
            order.Items
                .OrderBy(i => i.Id)
                .Select(i => new OrderDetailsItemDto(
                    i.MedicationId,
                    i.MedicationNameSnapshot,
                    i.MedicationCodeSnapshot,
                    i.Quantity))
                .ToList());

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
