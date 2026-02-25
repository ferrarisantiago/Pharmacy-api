using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Entities;
using PharmacyApi.Services;
using Xunit;

namespace PharmacyApi.Tests;

public class StorageReportsServiceTests
{
    private static readonly DateTime FixedNowUtc = new(2026, 2, 23, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetTodayReportUtcAsync_ReturnsDeliveredTodayCountsAndTopMedications()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        context.Orders.AddRange(
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: FixedNowUtc.AddHours(-6),
                deliveredAt: FixedNowUtc.AddHours(-5),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 2),
                    (2, "Ibuprofen 200mg", "MED-002", 3),
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: FixedNowUtc.AddHours(-3),
                deliveredAt: FixedNowUtc.AddHours(-2),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 4),
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: FixedNowUtc.AddDays(-1),
                deliveredAt: FixedNowUtc.Date.AddMinutes(-1),
                items:
                [
                    (3, "Paracetamol 500mg", "MED-003", 99),
                ]));

        await context.SaveChangesAsync();

        var service = new StorageReportsService(context);
        var report = await service.GetTodayReportUtcAsync(FixedNowUtc);

        Assert.Equal(DateOnly.FromDateTime(FixedNowUtc), report.Date);
        Assert.Equal(2, report.DeliveredOrdersCount);
        Assert.Equal(9, report.DeliveredItemsTotalQuantity);
        Assert.Collection(
            report.TopMedications,
            first =>
            {
                Assert.Equal(1, first.MedicationId);
                Assert.Equal("MED-001", first.Code);
                Assert.Equal(6, first.TotalQuantitySold);
            },
            second =>
            {
                Assert.Equal(2, second.MedicationId);
                Assert.Equal("MED-002", second.Code);
                Assert.Equal(3, second.TotalQuantitySold);
            });
    }

    [Fact]
    public async Task GetTodayReportUtcAsync_ExcludesCancelledOrders()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        context.Orders.AddRange(
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: FixedNowUtc.AddHours(-2),
                deliveredAt: FixedNowUtc.AddHours(-1),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 2),
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Cancelled,
                createdAt: FixedNowUtc.AddHours(-4),
                cancelledAt: FixedNowUtc.AddHours(-3),
                items:
                [
                    (2, "Ibuprofen 200mg", "MED-002", 50),
                ]));

        await context.SaveChangesAsync();

        var service = new StorageReportsService(context);
        var report = await service.GetTodayReportUtcAsync(FixedNowUtc);

        Assert.Equal(1, report.DeliveredOrdersCount);
        Assert.Equal(2, report.DeliveredItemsTotalQuantity);
        Assert.Single(report.TopMedications);
        Assert.DoesNotContain(report.TopMedications, x => x.MedicationId == 2);
    }

    [Fact]
    public async Task GetTodayReportUtcAsync_ExcludesPendingOrders()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        context.Orders.AddRange(
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: FixedNowUtc.AddHours(-2),
                deliveredAt: FixedNowUtc.AddHours(-1),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 1),
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Pending,
                createdAt: FixedNowUtc.AddHours(-4),
                items:
                [
                    (3, "Paracetamol 500mg", "MED-003", 75),
                ]));

        await context.SaveChangesAsync();

        var service = new StorageReportsService(context);
        var report = await service.GetTodayReportUtcAsync(FixedNowUtc);

        Assert.Equal(1, report.DeliveredOrdersCount);
        Assert.Equal(1, report.DeliveredItemsTotalQuantity);
        Assert.Single(report.TopMedications);
        Assert.DoesNotContain(report.TopMedications, x => x.MedicationId == 3);
    }

    [Fact]
    public async Task GetRangeReportUtcAsync_ExcludesPendingAndCancelledOrders()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        var from = new DateOnly(2026, 2, 20);
        var to = new DateOnly(2026, 2, 22);

        context.Orders.AddRange(
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: new DateTime(2026, 2, 20, 10, 0, 0, DateTimeKind.Utc),
                deliveredAt: new DateTime(2026, 2, 20, 12, 0, 0, DateTimeKind.Utc),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 2),
                    (2, "Ibuprofen 200mg", "MED-002", 1)
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Delivered,
                createdAt: new DateTime(2026, 2, 22, 8, 0, 0, DateTimeKind.Utc),
                deliveredAt: new DateTime(2026, 2, 22, 9, 0, 0, DateTimeKind.Utc),
                items:
                [
                    (1, "Amoxicillin 500mg", "MED-001", 3)
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Cancelled,
                createdAt: new DateTime(2026, 2, 21, 8, 0, 0, DateTimeKind.Utc),
                cancelledAt: new DateTime(2026, 2, 21, 9, 0, 0, DateTimeKind.Utc),
                items:
                [
                    (3, "Paracetamol 500mg", "MED-003", 50)
                ]),
            CreateOrder(
                customerName: "pharmacist@example.com",
                status: OrderStatus.Pending,
                createdAt: new DateTime(2026, 2, 21, 12, 0, 0, DateTimeKind.Utc),
                items:
                [
                    (4, "Metformin 500mg", "MED-004", 40)
                ]));

        await context.SaveChangesAsync();

        var service = new StorageReportsService(context);
        var report = await service.GetRangeReportUtcAsync(from, to);

        Assert.Equal(from, report.From);
        Assert.Equal(to, report.To);
        Assert.Equal(2, report.DeliveredOrdersCount);
        Assert.Equal(6, report.DeliveredItemsTotalQuantity);
        Assert.Equal(2, report.TopMedications.Count);
        Assert.DoesNotContain(report.TopMedications, x => x.MedicationId == 3 || x.MedicationId == 4);
    }

    private static PharmacyDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<PharmacyDbContext>()
            .UseSqlite(connection)
            .Options;

        return new PharmacyDbContext(options);
    }

    private static Order CreateOrder(
        string customerName,
        OrderStatus status,
        DateTime createdAt,
        DateTime? deliveredAt = null,
        DateTime? cancelledAt = null,
        params (int medicationId, string name, string code, int quantity)[] items)
    {
        return new Order
        {
            CustomerName = customerName,
            Status = status,
            CreatedAt = createdAt,
            DeliveredAt = deliveredAt,
            CancelledAt = cancelledAt,
            Items = items.Select(item => new OrderItem
            {
                MedicationId = item.medicationId,
                MedicationNameSnapshot = item.name,
                MedicationCodeSnapshot = item.code,
                Quantity = item.quantity
            }).ToList()
        };
    }
}
