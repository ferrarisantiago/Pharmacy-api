using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PharmacyApi.Entities;

namespace PharmacyApi.Data;

public class PharmacyDbContext(DbContextOptions<PharmacyDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Medication>()
            .HasIndex(m => m.Code)
            .IsUnique();

        modelBuilder.Entity<Supplier>()
            .HasIndex(s => s.Name);

        modelBuilder.Entity<Order>()
            .Property(o => o.CustomerName)
            .HasMaxLength(200);

        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        modelBuilder.Entity<Order>()
            .Property(o => o.CreatedAt);

        modelBuilder.Entity<Order>()
            .Property(o => o.DeliveredAt);

        modelBuilder.Entity<Order>()
            .Property(o => o.CancelledAt);

        modelBuilder.Entity<Order>()
            .Property(o => o.CancelledReason)
            .HasMaxLength(500);

        modelBuilder.Entity<Medication>()
            .Property(m => m.MinimumStockLevel)
            .HasDefaultValue(5);

        modelBuilder.Entity<Medication>()
            .Property(m => m.IsDeleted)
            .HasDefaultValue(false);

        modelBuilder.Entity<Medication>()
            .HasOne(m => m.Supplier)
            .WithMany(s => s.Medications)
            .HasForeignKey(m => m.SupplierId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<ApplicationUser>()
            .Property(u => u.IsActive)
            .HasDefaultValue(true);

        modelBuilder.Entity<Supplier>()
            .Property(s => s.IsActive)
            .HasDefaultValue(true);

        modelBuilder.Entity<Supplier>()
            .Property(s => s.CreatedAt);

        modelBuilder.Entity<StockMovement>()
            .HasKey(sm => sm.Id);

        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.Type)
            .HasConversion<string>()
            .HasMaxLength(50);

        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.Notes)
            .HasMaxLength(500);

        modelBuilder.Entity<StockMovement>()
            .Property(sm => sm.CreatedAt);

        modelBuilder.Entity<StockMovement>()
            .HasIndex(sm => new { sm.MedicationId, sm.CreatedAt });

        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.Medication)
            .WithMany(m => m.StockMovements)
            .HasForeignKey(sm => sm.MedicationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.CreatedByUser)
            .WithMany()
            .HasForeignKey(sm => sm.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrder>()
            .HasKey(po => po.Id);

        modelBuilder.Entity<PurchaseOrder>()
            .Property(po => po.Status)
            .HasConversion<string>()
            .HasMaxLength(50);

        modelBuilder.Entity<PurchaseOrder>()
            .Property(po => po.CreatedAt);

        modelBuilder.Entity<PurchaseOrder>()
            .HasIndex(po => new { po.Status, po.CreatedAt });

        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(po => po.Supplier)
            .WithMany(s => s.PurchaseOrders)
            .HasForeignKey(po => po.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(po => po.CreatedByUser)
            .WithMany()
            .HasForeignKey(po => po.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrderItem>()
            .HasKey(poi => poi.Id);

        modelBuilder.Entity<PurchaseOrderItem>()
            .HasIndex(poi => new { poi.PurchaseOrderId, poi.MedicationId })
            .IsUnique();

        modelBuilder.Entity<PurchaseOrderItem>()
            .HasOne(poi => poi.PurchaseOrder)
            .WithMany(po => po.Items)
            .HasForeignKey(poi => poi.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PurchaseOrderItem>()
            .HasOne(poi => poi.Medication)
            .WithMany()
            .HasForeignKey(poi => poi.MedicationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .Property(oi => oi.MedicationNameSnapshot)
            .HasMaxLength(200);

        modelBuilder.Entity<OrderItem>()
            .Property(oi => oi.MedicationCodeSnapshot)
            .HasMaxLength(50);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>()
            .HasOne(oi => oi.Medication)
            .WithMany(m => m.OrderItems)
            .HasForeignKey(oi => oi.MedicationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OrderItem>()
            .HasIndex(oi => new { oi.OrderId, oi.MedicationId })
            .IsUnique();

        modelBuilder.Entity<Medication>()
            .HasData(
                new Medication
                {
                    Id = 1,
                    Code = "MED-001",
                    Name = "Amoxicillin 500mg",
                    Description = "Antibiotic capsule used for bacterial infections.",
                    Indications = "Respiratory tract infections, ear infections, skin infections.",
                    ImageUrl = null,
                    StockQuantity = 120,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 2,
                    Code = "MED-002",
                    Name = "Ibuprofen 200mg",
                    Description = "Nonsteroidal anti-inflammatory tablet for pain and fever relief.",
                    Indications = "Headache, muscle pain, fever, mild arthritis pain.",
                    ImageUrl = null,
                    StockQuantity = 300,
                    MinimumStockLevel = 15
                },
                new Medication
                {
                    Id = 3,
                    Code = "MED-003",
                    Name = "Paracetamol 500mg",
                    Description = "Analgesic and antipyretic tablet.",
                    Indications = "Fever, headache, minor aches and pains.",
                    ImageUrl = null,
                    StockQuantity = 450,
                    MinimumStockLevel = 20
                },
                new Medication
                {
                    Id = 4,
                    Code = "MED-004",
                    Name = "Metformin 500mg",
                    Description = "Oral antidiabetic medication.",
                    Indications = "Type 2 diabetes mellitus blood sugar control.",
                    ImageUrl = "https://example.com/images/metformin-500.jpg",
                    StockQuantity = 180,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 5,
                    Code = "MED-005",
                    Name = "Atorvastatin 20mg",
                    Description = "Lipid-lowering statin tablet.",
                    Indications = "High cholesterol, cardiovascular risk reduction.",
                    ImageUrl = "https://example.com/images/atorvastatin-20.jpg",
                    StockQuantity = 140,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 6,
                    Code = "MED-006",
                    Name = "Lisinopril 10mg",
                    Description = "ACE inhibitor tablet.",
                    Indications = "Hypertension, heart failure, post-myocardial infarction care.",
                    ImageUrl = null,
                    StockQuantity = 210,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 7,
                    Code = "MED-007",
                    Name = "Omeprazole 20mg",
                    Description = "Proton pump inhibitor capsule.",
                    Indications = "GERD, gastric ulcer, acid reflux symptoms.",
                    ImageUrl = "https://example.com/images/omeprazole-20.jpg",
                    StockQuantity = 260,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 8,
                    Code = "MED-008",
                    Name = "Cetirizine 10mg",
                    Description = "Antihistamine tablet for allergy relief.",
                    Indications = "Allergic rhinitis, urticaria, sneezing and itchy eyes.",
                    ImageUrl = null,
                    StockQuantity = 330,
                    MinimumStockLevel = 10
                },
                new Medication
                {
                    Id = 9,
                    Code = "MED-009",
                    Name = "Salbutamol Inhaler 100mcg",
                    Description = "Short-acting bronchodilator inhaler.",
                    Indications = "Asthma symptom relief and bronchospasm treatment.",
                    ImageUrl = "https://example.com/images/salbutamol-100.jpg",
                    StockQuantity = 95,
                    MinimumStockLevel = 100
                },
                new Medication
                {
                    Id = 10,
                    Code = "MED-010",
                    Name = "Azithromycin 250mg",
                    Description = "Macrolide antibiotic tablet.",
                    Indications = "Respiratory infections, skin infections, sinusitis.",
                    ImageUrl = null,
                    StockQuantity = 110,
                    MinimumStockLevel = 10
                }
            );
    }
}
