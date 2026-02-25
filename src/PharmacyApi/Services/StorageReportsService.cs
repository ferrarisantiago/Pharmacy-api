using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;

namespace PharmacyApi.Services;

public class StorageReportsService(PharmacyDbContext dbContext)
{
    public Task<StorageTodayReportDto> GetTodayReportUtcAsync() => GetTodayReportUtcAsync(DateTime.UtcNow);

    public async Task<StorageTodayReportDto> GetTodayReportUtcAsync(DateTime utcNow)
    {
        var dayStartUtc = utcNow.Date;
        var dayEndUtc = dayStartUtc.AddDays(1);

        var deliveredTodayOrdersQuery = dbContext.Orders
            .AsNoTracking()
            .Where(o =>
                o.Status == OrderStatus.Delivered &&
                o.DeliveredAt.HasValue &&
                o.DeliveredAt.Value >= dayStartUtc &&
                o.DeliveredAt.Value < dayEndUtc);

        var deliveredOrdersCount = await deliveredTodayOrdersQuery.CountAsync();

        var deliveredItemsQuery = dbContext.OrderItems
            .AsNoTracking()
            .Where(i =>
                i.Order.Status == OrderStatus.Delivered &&
                i.Order.DeliveredAt.HasValue &&
                i.Order.DeliveredAt.Value >= dayStartUtc &&
                i.Order.DeliveredAt.Value < dayEndUtc);

        var deliveredItemsTotalQuantity = await deliveredItemsQuery
            .Select(i => (int?)i.Quantity)
            .SumAsync() ?? 0;

        var topMedications = await deliveredItemsQuery
            .GroupBy(i => new
            {
                i.MedicationId,
                i.MedicationNameSnapshot,
                i.MedicationCodeSnapshot
            })
            .Select(g => new
            {
                g.Key.MedicationId,
                Name = g.Key.MedicationNameSnapshot,
                Code = g.Key.MedicationCodeSnapshot,
                TotalQuantitySold = g.Sum(i => i.Quantity)
            })
            .OrderByDescending(x => x.TotalQuantitySold)
            .ThenBy(x => x.Name)
            .Take(10)
            .Select(x => new StorageTopMedicationDto(
                x.MedicationId,
                x.Name,
                x.Code,
                x.TotalQuantitySold))
            .ToListAsync();

        return new StorageTodayReportDto(
            DateOnly.FromDateTime(dayStartUtc),
            deliveredOrdersCount,
            deliveredItemsTotalQuantity,
            topMedications);
    }

    public async Task<AdminRangeReportDto> GetRangeReportUtcAsync(DateOnly from, DateOnly to)
    {
        var rangeStartUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rangeEndUtcExclusive = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var deliveredOrdersQuery = dbContext.Orders
            .AsNoTracking()
            .Where(o =>
                o.Status == OrderStatus.Delivered &&
                o.DeliveredAt.HasValue &&
                o.DeliveredAt.Value >= rangeStartUtc &&
                o.DeliveredAt.Value < rangeEndUtcExclusive);

        var deliveredOrdersCount = await deliveredOrdersQuery.CountAsync();

        var deliveredItemsQuery = dbContext.OrderItems
            .AsNoTracking()
            .Where(i =>
                i.Order.Status == OrderStatus.Delivered &&
                i.Order.DeliveredAt.HasValue &&
                i.Order.DeliveredAt.Value >= rangeStartUtc &&
                i.Order.DeliveredAt.Value < rangeEndUtcExclusive);

        var deliveredItemsTotalQuantity = await deliveredItemsQuery
            .Select(i => (int?)i.Quantity)
            .SumAsync() ?? 0;

        var topMedications = await deliveredItemsQuery
            .GroupBy(i => new
            {
                i.MedicationId,
                i.MedicationNameSnapshot,
                i.MedicationCodeSnapshot
            })
            .Select(g => new
            {
                g.Key.MedicationId,
                Name = g.Key.MedicationNameSnapshot,
                Code = g.Key.MedicationCodeSnapshot,
                TotalQuantitySold = g.Sum(i => i.Quantity)
            })
            .OrderByDescending(x => x.TotalQuantitySold)
            .ThenBy(x => x.Name)
            .Take(10)
            .Select(x => new StorageTopMedicationDto(
                x.MedicationId,
                x.Name,
                x.Code,
                x.TotalQuantitySold))
            .ToListAsync();

        return new AdminRangeReportDto(
            from,
            to,
            deliveredOrdersCount,
            deliveredItemsTotalQuantity,
            topMedications);
    }
}
