using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PharmacyApi.Auth;
using PharmacyApi.Dtos;
using PharmacyApi.Services;

namespace PharmacyApi.Controllers;

[ApiController]
[Route("api/purchase-orders")]
[Authorize(Roles = IdentitySeedService.SupervisorRole)]
public class PurchaseOrdersController(PurchaseOrderService purchaseOrderService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<PurchaseOrderDto>>> GetPurchaseOrders()
    {
        var items = await purchaseOrderService.GetPurchaseOrdersAsync();
        return Ok(items);
    }

    [HttpPost]
    public async Task<ActionResult<PurchaseOrderDto>> CreatePurchaseOrder([FromBody] CreatePurchaseOrderRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user id could not be resolved.");
        }

        var result = await purchaseOrderService.CreatePurchaseOrderAsync(request, userId);
        return result.Status switch
        {
            PurchaseOrderActionStatus.Invalid => ProblemResponse(StatusCodes.Status400BadRequest, "Invalid purchase order", result.ErrorMessage ?? "Invalid request."),
            _ => Created($"/api/purchase-orders/{result.PurchaseOrder!.Id}", result.PurchaseOrder)
        };
    }

    [HttpPut("{id:guid}/receive")]
    public async Task<ActionResult<PurchaseOrderDto>> ReceivePurchaseOrder(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return ProblemResponse(StatusCodes.Status400BadRequest, "Invalid user", "Authenticated user id could not be resolved.");
        }

        var result = await purchaseOrderService.ReceivePurchaseOrderAsync(id, userId);
        return result.Status switch
        {
            PurchaseOrderActionStatus.NotFound => ProblemResponse(StatusCodes.Status404NotFound, "Purchase order not found", $"Purchase order {id} was not found."),
            PurchaseOrderActionStatus.Invalid => ProblemResponse(StatusCodes.Status409Conflict, "Purchase order cannot be received", result.ErrorMessage ?? "Invalid purchase order state."),
            _ => Ok(result.PurchaseOrder)
        };
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<PurchaseOrderDto>> CancelPurchaseOrder(Guid id)
    {
        var result = await purchaseOrderService.CancelPurchaseOrderAsync(id);
        return result.Status switch
        {
            PurchaseOrderActionStatus.NotFound => ProblemResponse(StatusCodes.Status404NotFound, "Purchase order not found", $"Purchase order {id} was not found."),
            PurchaseOrderActionStatus.Invalid => ProblemResponse(StatusCodes.Status409Conflict, "Purchase order cannot be cancelled", result.ErrorMessage ?? "Invalid purchase order state."),
            _ => Ok(result.PurchaseOrder)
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
