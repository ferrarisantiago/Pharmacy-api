using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PharmacyApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialMedicationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Medications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Indications = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    ImageUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    StockQuantity = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Medications", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Medications",
                columns: new[] { "Id", "Code", "Description", "ImageUrl", "Indications", "Name", "StockQuantity" },
                values: new object[,]
                {
                    { 1, "MED-001", "Antibiotic capsule used for bacterial infections.", null, "Respiratory tract infections, ear infections, skin infections.", "Amoxicillin 500mg", 120 },
                    { 2, "MED-002", "Nonsteroidal anti-inflammatory tablet for pain and fever relief.", null, "Headache, muscle pain, fever, mild arthritis pain.", "Ibuprofen 200mg", 300 },
                    { 3, "MED-003", "Analgesic and antipyretic tablet.", null, "Fever, headache, minor aches and pains.", "Paracetamol 500mg", 450 },
                    { 4, "MED-004", "Oral antidiabetic medication.", "https://example.com/images/metformin-500.jpg", "Type 2 diabetes mellitus blood sugar control.", "Metformin 500mg", 180 },
                    { 5, "MED-005", "Lipid-lowering statin tablet.", "https://example.com/images/atorvastatin-20.jpg", "High cholesterol, cardiovascular risk reduction.", "Atorvastatin 20mg", 140 },
                    { 6, "MED-006", "ACE inhibitor tablet.", null, "Hypertension, heart failure, post-myocardial infarction care.", "Lisinopril 10mg", 210 },
                    { 7, "MED-007", "Proton pump inhibitor capsule.", "https://example.com/images/omeprazole-20.jpg", "GERD, gastric ulcer, acid reflux symptoms.", "Omeprazole 20mg", 260 },
                    { 8, "MED-008", "Antihistamine tablet for allergy relief.", null, "Allergic rhinitis, urticaria, sneezing and itchy eyes.", "Cetirizine 10mg", 330 },
                    { 9, "MED-009", "Short-acting bronchodilator inhaler.", "https://example.com/images/salbutamol-100.jpg", "Asthma symptom relief and bronchospasm treatment.", "Salbutamol Inhaler 100mcg", 95 },
                    { 10, "MED-010", "Macrolide antibiotic tablet.", null, "Respiratory infections, skin infections, sinusitis.", "Azithromycin 250mg", 110 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Medications_Code",
                table: "Medications",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Medications");
        }
    }
}
