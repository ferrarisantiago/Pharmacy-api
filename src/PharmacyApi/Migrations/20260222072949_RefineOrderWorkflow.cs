using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PharmacyApi.Migrations
{
    /// <inheritdoc />
    public partial class RefineOrderWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DeliveredAtUtc",
                table: "Orders",
                newName: "DeliveredAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                table: "Orders",
                newName: "CreatedAt");

            migrationBuilder.AddColumn<string>(
                name: "MedicationCodeSnapshot",
                table: "OrderItems",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MedicationNameSnapshot",
                table: "OrderItems",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(
                """
                UPDATE OrderItems
                SET MedicationNameSnapshot = COALESCE((SELECT Name FROM Medications WHERE Medications.Id = OrderItems.MedicationId), MedicationNameSnapshot),
                    MedicationCodeSnapshot = COALESCE((SELECT Code FROM Medications WHERE Medications.Id = OrderItems.MedicationId), MedicationCodeSnapshot)
                WHERE MedicationNameSnapshot = '' OR MedicationCodeSnapshot = '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MedicationCodeSnapshot",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "MedicationNameSnapshot",
                table: "OrderItems");

            migrationBuilder.RenameColumn(
                name: "DeliveredAt",
                table: "Orders",
                newName: "DeliveredAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Orders",
                newName: "CreatedAtUtc");
        }
    }
}
