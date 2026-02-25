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
[Route("api/storage/orders")]
[Authorize(Roles = IdentitySeedService.StorageRole + "," + IdentitySeedService.SupervisorRole)]
public class StorageOrdersController(
    PharmacyDbContext dbContext,
    ILogger<StorageOrdersController> logger,
    MedicationService medicationService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<OrderSummaryDto>>> GetPendingOrders()
    {
        var orders = await dbContext.Orders
            .AsNoTracking()
            .Where(o => o.Status == OrderStatus.Pending)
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
    public async Task<ActionResult<OrderDetailsDto>> GetPendingOrderById(int id)
    {
        var order = await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.Status == OrderStatus.Pending);

        if (order is null)
        {
            return ProblemResponse(StatusCodes.Status404NotFound, "Order not found", $"Pending order with id {id} was not found.");
        }

        return Ok(MapOrderDetails(order));
    }

    [HttpPost("{id:int}/deliver")]
    public async Task<ActionResult<OrderDetailsDto>> DeliverOrder(int id)
    {
        logger.LogInformation("Delivery requested for order {OrderId}.", id);

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user id could not be resolved.");
        }

        var order = await dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            logger.LogWarning("Delivery failed for order {OrderId}: order not found.", id);
            return ProblemResponse(StatusCodes.Status404NotFound, "Order not found", $"Order with id {id} was not found.");
        }

        if (order.Status != OrderStatus.Pending)
        {
            logger.LogWarning("Delivery rejected for order {OrderId}: current status is {Status}.", id, order.Status);
            return ProblemResponse(
                StatusCodes.Status409Conflict,
                "Order cannot be delivered",
                $"Order {id} is in '{order.Status}' status and cannot be delivered.");
        }

        var medicationIds = order.Items.Select(i => i.MedicationId).Distinct().ToList();
        var medications = await dbContext.Medications
            .Where(m => medicationIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        foreach (var item in order.Items)
        {
            if (!medications.TryGetValue(item.MedicationId, out var medication))
            {
                logger.LogWarning("Delivery failed for order {OrderId}: medication {MedicationId} no longer exists.", id, item.MedicationId);
                return ProblemResponse(
                    StatusCodes.Status409Conflict,
                    "Stock changed",
                    $"Medication {item.MedicationId} is no longer available for delivery.");
            }

            if (medication.StockQuantity < item.Quantity)
            {
                logger.LogWarning(
                    "Delivery conflict for order {OrderId}: medication {MedicationId} requested {Requested} but only {Available} available.",
                    id,
                    item.MedicationId,
                    item.Quantity,
                    medication.StockQuantity);

                return ProblemResponse(
                    StatusCodes.Status409Conflict,
                    "Stock changed",
                    $"Stock changed for medication {item.MedicationId} ({item.MedicationNameSnapshot}). Requested {item.Quantity}, available {medication.StockQuantity}.");
            }
        }

        foreach (var item in order.Items)
        {
            var updateResult = await medicationService.UpdateStockAsync(
                item.MedicationId,
                -item.Quantity,
                StockMovementType.Sale,
                userId,
                referenceId: null,
                notes: $"Order #{order.Id} delivered.",
                saveChanges: false);

            if (updateResult.Status != MedicationStockUpdateStatus.Success)
            {
                return ProblemResponse(
                    StatusCodes.Status409Conflict,
                    "Stock changed",
                    updateResult.ErrorMessage ?? $"Stock update failed for medication {item.MedicationId}.");
            }
        }

        order.Status = OrderStatus.Delivered;
        order.DeliveredAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();
        await transaction.CommitAsync();

        logger.LogInformation("Order {OrderId} delivered successfully at {DeliveredAt}.", id, order.DeliveredAt);

        return Ok(MapOrderDetails(order));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<OrderDetailsDto>> CancelOrder(int id, [FromBody] CancelOrderRequestDto? request)
    {
        logger.LogInformation("Cancellation requested for order {OrderId}.", id);

        var order = await dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            logger.LogWarning("Cancellation failed for order {OrderId}: order not found.", id);
            return ProblemResponse(StatusCodes.Status404NotFound, "Order not found", $"Order with id {id} was not found.");
        }

        if (order.Status != OrderStatus.Pending)
        {
            logger.LogWarning("Cancellation rejected for order {OrderId}: current status is {Status}.", id, order.Status);
            return ProblemResponse(
                StatusCodes.Status409Conflict,
                "Order cannot be cancelled",
                "Only pending orders can be cancelled.");
        }

        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = DateTime.UtcNow;
        order.CancelledReason = string.IsNullOrWhiteSpace(request?.CancelledReason)
            ? null
            : request!.CancelledReason.Trim();

        await dbContext.SaveChangesAsync();

        logger.LogInformation("Order {OrderId} cancelled successfully at {CancelledAt}.", id, order.CancelledAt);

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
