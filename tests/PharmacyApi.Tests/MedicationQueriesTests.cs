using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Controllers;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;
using Xunit;

namespace PharmacyApi.Tests;

public class MedicationQueriesTests
{
    [Fact]
    public async Task GetMedications_ExcludesSoftDeletedMedications()
    {
        await using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        await using var context = CreateContext(connection);
        await context.Database.EnsureCreatedAsync();

        context.Medications.AddRange(
            new Medication
            {
                Code = "SUPTEST-ACTIVE",
                Name = "Supervisor Test Active",
                Description = "Active medication",
                Indications = "Testing",
                StockQuantity = 10,
                MinimumStockLevel = 1,
                IsDeleted = false
            },
            new Medication
            {
                Code = "SUPTEST-DELETED",
                Name = "Supervisor Test Deleted",
                Description = "Deleted medication",
                Indications = "Testing",
                StockQuantity = 5,
                MinimumStockLevel = 1,
                IsDeleted = true
            });
        await context.SaveChangesAsync();

        var controller = new MedicationsController(context);
        var result = await controller.GetMedications(query: "SUPTEST", page: 1, pageSize: 20);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var payload = Assert.IsType<PagedResultDto<MedicationListItemDto>>(ok.Value);
        Assert.Single(payload.Items);
        Assert.Equal("SUPTEST-ACTIVE", payload.Items.Single().Code);
    }

    private static PharmacyDbContext CreateContext(SqliteConnection connection)
    {
        var options = new DbContextOptionsBuilder<PharmacyDbContext>()
            .UseSqlite(connection)
            .Options;

        return new PharmacyDbContext(options);
    }
}
