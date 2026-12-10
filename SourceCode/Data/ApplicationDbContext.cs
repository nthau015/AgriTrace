using AgriTraceSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<CultivationRecord> CultivationRecords => Set<CultivationRecord>();
    public DbSet<HarvestRecord> HarvestRecords => Set<HarvestRecord>();
    public DbSet<PackagingRecord> PackagingRecords => Set<PackagingRecord>();
    public DbSet<BatchQRCode> BatchQRCodes => Set<BatchQRCode>();
    public DbSet<BatchStatusHistory> BatchStatusHistories => Set<BatchStatusHistory>();
    public DbSet<QualityInspection> QualityInspections => Set<QualityInspection>();
    public DbSet<BatchTransfer> BatchTransfers => Set<BatchTransfer>();
    public DbSet<BatchAlert> BatchAlerts => Set<BatchAlert>();
    public DbSet<RecallCase> RecallCases => Set<RecallCase>();
    public DbSet<RecallRecipient> RecallRecipients => Set<RecallRecipient>();
    public DbSet<UserScanHistory> UserScanHistories => Set<UserScanHistory>();
    public DbSet<QrScanLog> QrScanLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 1. Product -> ProductCategory
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // 2. Users -> Organizations
        modelBuilder.Entity<AppUser>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<AppUser>()
            .HasOne(u => u.Organization)
            .WithMany(o => o.Users)
            .HasForeignKey(u => u.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // 3. Batches
        modelBuilder.Entity<Batch>()
            .HasIndex(b => b.BatchCode)
            .IsUnique();

        modelBuilder.Entity<Batch>()
            .HasOne(b => b.Creator)
            .WithMany()
            .HasForeignKey(b => b.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Batch>()
            .HasOne(b => b.Product)
            .WithMany(p => p.Batches)
            .HasForeignKey(b => b.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Batch>()
            .HasOne(b => b.Producer)
            .WithMany(o => o.ProducedBatches)
            .HasForeignKey(b => b.ProducerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Batch>()
            .HasOne(b => b.ParentBatch)
            .WithMany(b => b.ChildBatches)
            .HasForeignKey(b => b.ParentBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        // 4. CultivationRecords
        modelBuilder.Entity<CultivationRecord>()
            .HasOne(c => c.Batch)
            .WithMany(b => b.CultivationRecords)
            .HasForeignKey(c => c.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CultivationRecord>()
            .HasOne(c => c.Performer)
            .WithMany()
            .HasForeignKey(c => c.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 5. HarvestRecords
        modelBuilder.Entity<HarvestRecord>()
            .HasOne(h => h.Batch)
            .WithMany(b => b.HarvestRecords)
            .HasForeignKey(h => h.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<HarvestRecord>()
            .HasOne(h => h.Performer)
            .WithMany()
            .HasForeignKey(h => h.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 6. PackagingRecords
        modelBuilder.Entity<PackagingRecord>()
            .HasOne(p => p.Batch)
            .WithMany(b => b.PackagingRecords)
            .HasForeignKey(p => p.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PackagingRecord>()
            .HasOne(p => p.Performer)
            .WithMany()
            .HasForeignKey(p => p.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 7. BatchQRCodes
        modelBuilder.Entity<BatchQRCode>()
            .HasIndex(q => q.QRToken)
            .IsUnique();

        modelBuilder.Entity<BatchQRCode>()
            .HasOne(q => q.Batch)
            .WithMany(b => b.BatchQRCodes)
            .HasForeignKey(q => q.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchQRCode>()
            .HasOne(q => q.Creator)
            .WithMany()
            .HasForeignKey(q => q.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 8. BatchStatusHistories
        modelBuilder.Entity<BatchStatusHistory>()
            .HasOne(h => h.Batch)
            .WithMany(b => b.StatusHistories)
            .HasForeignKey(h => h.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchStatusHistory>()
            .HasOne(h => h.Changer)
            .WithMany()
            .HasForeignKey(h => h.ChangedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 9. QualityInspections
        modelBuilder.Entity<QualityInspection>()
            .HasOne(i => i.Batch)
            .WithMany(b => b.QualityInspections)
            .HasForeignKey(i => i.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<QualityInspection>()
            .HasOne(i => i.InspectorOrganization)
            .WithMany()
            .HasForeignKey(i => i.InspectorOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<QualityInspection>()
            .HasOne(i => i.InspectorUser)
            .WithMany()
            .HasForeignKey(i => i.InspectorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // 10. BatchTransfers
        modelBuilder.Entity<BatchTransfer>()
            .HasOne(t => t.Batch)
            .WithMany(b => b.BatchTransfers)
            .HasForeignKey(t => t.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchTransfer>()
            .HasOne(t => t.FromOrganization)
            .WithMany()
            .HasForeignKey(t => t.FromOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BatchTransfer>()
            .HasOne(t => t.ToOrganization)
            .WithMany()
            .HasForeignKey(t => t.ToOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BatchTransfer>()
            .HasOne(t => t.Confirmer)
            .WithMany()
            .HasForeignKey(t => t.ConfirmedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 11. BatchAlerts
        modelBuilder.Entity<BatchAlert>()
            .HasOne(a => a.Batch)
            .WithMany(b => b.BatchAlerts)
            .HasForeignKey(a => a.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BatchAlert>()
            .HasOne(a => a.Creator)
            .WithMany()
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BatchAlert>()
            .HasOne(a => a.Inspection)
            .WithMany()
            .HasForeignKey(a => a.InspectionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BatchAlert>()
            .HasOne(a => a.InspectorOrganization)
            .WithMany()
            .HasForeignKey(a => a.InspectorOrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        // 12. RecallCases
        modelBuilder.Entity<RecallCase>()
            .HasOne(r => r.Batch)
            .WithMany(b => b.RecallCases)
            .HasForeignKey(r => r.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecallCase>()
            .HasOne(r => r.Creator)
            .WithMany()
            .HasForeignKey(r => r.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        // 13. RecallRecipients
        modelBuilder.Entity<RecallRecipient>()
            .HasOne(rr => rr.RecallCase)
            .WithMany(rc => rc.RecallRecipients)
            .HasForeignKey(rr => rr.RecallId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecallRecipient>()
            .HasOne(rr => rr.Organization)
            .WithMany()
            .HasForeignKey(rr => rr.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RecallRecipient>()
            .HasOne(rr => rr.Transfer)
            .WithMany(t => t.RecallRecipients)
            .HasForeignKey(rr => rr.TransferId)
            .OnDelete(DeleteBehavior.Restrict);

        // 14. UserScanHistories
        modelBuilder.Entity<UserScanHistory>()
            .HasOne(sh => sh.User)
            .WithMany(u => u.ScanHistories)
            .HasForeignKey(sh => sh.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserScanHistory>()
            .HasOne(sh => sh.Batch)
            .WithMany()
            .HasForeignKey(sh => sh.BatchId)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<UserScanHistory>()
            .HasOne(sh => sh.QRCode)
            .WithMany()
            .HasForeignKey(sh => sh.QRCodeId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}