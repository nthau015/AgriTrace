using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AgriTraceSystem.Models;

/// <summary>
/// 1. Bảng ProductCategories - Danh mục nhóm nông sản
/// </summary>
[Table("ProductCategories")]
public class ProductCategory
{
    [Key]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
    [StringLength(150)]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

/// <summary>
/// 2. Bảng Products - Thông tin sản phẩm nông sản
/// </summary>
[Table("Products")]
public class Product
{
    [Key]
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên nông sản")]
    [StringLength(200)]
    public string ProductName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính")]
    [StringLength(30)]
    public string Unit { get; set; } = "Kg";

    [StringLength(500)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public int CategoryId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ReferencePrice { get; set; }

    [StringLength(100)]
    public string? CertificationStandard { get; set; } = "VietGAP";

    [StringLength(300)]
    public string? StorageGuide { get; set; }

    public ProductCategory? Category { get; set; }
    public ICollection<Batch> Batches { get; set; } = new List<Batch>();
}

/// <summary>
/// 3. Bảng Organizations - Tổ chức trong chuỗi cung ứng
/// </summary>
[Table("Organizations")]
public class Organization
{
    [Key]
    public int OrganizationId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên đơn vị/tổ chức")]
    [StringLength(250)]
    public string OrganizationName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn loại hình tổ chức")]
    [StringLength(100)]
    public string OrganizationType { get; set; } = "Cơ sở sản xuất";

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
    [StringLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [StringLength(15)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    public ICollection<Batch> ProducedBatches { get; set; } = new List<Batch>();
}

/// <summary>
/// 4. Bảng Users - Người dùng hệ thống (Admin, Producer, Packager, Inspector, Distributor, Customer)
/// </summary>
[Table("Users")]
public class AppUser
{
    [Key]
    [StringLength(450)]
    public string UserId { get; set; } = Guid.NewGuid().ToString();

    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
    [StringLength(15)]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [StringLength(50)]
    public string Role { get; set; } = "Customer";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int OrganizationId { get; set; }
    public Organization? Organization { get; set; }

    public ICollection<UserScanHistory> ScanHistories { get; set; } = new List<UserScanHistory>();
}

/// <summary>
/// 5. Bảng Batches - Lô nông sản định danh truy xuất nguồn gốc
/// </summary>
[Table("Batches")]
public class Batch
{
    [Key]
    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    public int ProductId { get; set; }

    public int ProducerId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã lô")]
    [StringLength(50)]
    public string BatchCode { get; set; } = string.Empty;

    public DateTime ProductionDate { get; set; } = DateTime.Now;

    public DateTime? ExpectedHarvestDate { get; set; }

    public DateTime? HarvestDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal InitialQuantity { get; set; }

    [Required]
    [StringLength(30)]
    public string Unit { get; set; } = "Kg";

    [StringLength(500)]
    public string? OriginDescription { get; set; }

    [Required]
    [StringLength(50)]
    public string Status { get; set; } = "Đang canh tác";

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public int? ParentBatchId { get; set; }

    public AppUser? Creator { get; set; }
    public Product? Product { get; set; }
    public Organization? Producer { get; set; }
    public Batch? ParentBatch { get; set; }
    public ICollection<Batch> ChildBatches { get; set; } = new List<Batch>();

    public ICollection<CultivationRecord> CultivationRecords { get; set; } = new List<CultivationRecord>();
    public ICollection<HarvestRecord> HarvestRecords { get; set; } = new List<HarvestRecord>();
    public ICollection<PackagingRecord> PackagingRecords { get; set; } = new List<PackagingRecord>();
    public ICollection<BatchQRCode> BatchQRCodes { get; set; } = new List<BatchQRCode>();
    public ICollection<BatchStatusHistory> StatusHistories { get; set; } = new List<BatchStatusHistory>();
    public ICollection<QualityInspection> QualityInspections { get; set; } = new List<QualityInspection>();
    public ICollection<BatchTransfer> BatchTransfers { get; set; } = new List<BatchTransfer>();
    public ICollection<BatchAlert> BatchAlerts { get; set; } = new List<BatchAlert>();
    public ICollection<RecallCase> RecallCases { get; set; } = new List<RecallCase>();
}

/// <summary>
/// 6. Bảng CultivationRecords - Nhật ký điện tử quá trình chăm sóc / canh tác
/// </summary>
[Table("CultivationRecords")]
public class CultivationRecord
{
    [Key]
    public int CultivationRecordId { get; set; }

    [Required]
    [StringLength(450)]
    public string PerformedBy { get; set; } = string.Empty;

    public int BatchId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn hoặc nhập loại công việc")]
    [StringLength(150)]
    public string ActivityType { get; set; } = string.Empty;

    public DateTime ActivityDate { get; set; } = DateTime.Now;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập vật tư sử dụng")]
    [StringLength(500)]
    public string MaterialsUsed { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Notes { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Performer { get; set; }
}

/// <summary>
/// 7. Bảng HarvestRecords - Nhật ký thu hoạch nông sản
/// </summary>
[Table("HarvestRecords")]
public class HarvestRecord
{
    [Key]
    public int HarvestRecordId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string PerformedBy { get; set; } = string.Empty;

    public DateTime HarvestDate { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [Required]
    [StringLength(30)]
    public string Unit { get; set; } = "Kg";

    [StringLength(500)]
    public string? Notes { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Performer { get; set; }
}

/// <summary>
/// 8. Bảng PackagingRecords - Hồ sơ sơ chế & đóng gói theo lô
/// </summary>
[Table("PackagingRecords")]
public class PackagingRecord
{
    [Key]
    public int PackagingRecordId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string PerformedBy { get; set; } = string.Empty;

    public DateTime PackagingDate { get; set; } = DateTime.Now;

    public int Quantity { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập quy cách / loại bao bì")]
    [StringLength(200)]
    public string PackageType { get; set; } = string.Empty;

    public int PackageCount { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Performer { get; set; }
}

/// <summary>
/// 9. Bảng BatchQRCodes - Định danh Mã QR động cho lô hàng
/// </summary>
[Table("BatchQRCodes")]
public class BatchQRCode
{
    [Key]
    public int QRCodeId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string QRToken { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string QRUrl { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public bool IsActive { get; set; } = true;

    public int ScanCount { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Creator { get; set; }
}

/// <summary>
/// 10. Bảng BatchStatusHistories - Lưu vết thay đổi trạng thái lô nông sản
/// </summary>
[Table("BatchStatusHistories")]
public class BatchStatusHistory
{
    [Key]
    public int HistoryId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string ChangedBy { get; set; } = string.Empty;

    [StringLength(50)]
    public string? OldStatus { get; set; }

    [Required]
    [StringLength(50)]
    public string NewStatus { get; set; } = string.Empty;

    public DateTime ChangedAt { get; set; } = DateTime.Now;

    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    public Batch? Batch { get; set; }
    public AppUser? Changer { get; set; }
}

/// <summary>
/// 11. Bảng QualityInspections - Biên bản kiểm định chất lượng & An toàn thực phẩm
/// </summary>
[Table("QualityInspections")]
public class QualityInspection
{
    [Key]
    public int InspectionId { get; set; }

    public int BatchId { get; set; }

    public int InspectorOrganizationId { get; set; }

    [Required]
    [StringLength(450)]
    public string InspectorUserId { get; set; } = string.Empty;

    public DateTime InspectionDate { get; set; } = DateTime.Now;

    [Required(ErrorMessage = "Vui lòng nhập loại hình kiểm định")]
    [StringLength(150)]
    public string InspectionType { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Result { get; set; } = "Đạt";

    [Required(ErrorMessage = "Vui lòng nhập chi tiết kết quả kiểm nghiệm")]
    [StringLength(1500)]
    public string Details { get; set; } = string.Empty;

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }

    public Batch? Batch { get; set; }
    public Organization? InspectorOrganization { get; set; }
    public AppUser? InspectorUser { get; set; }
}

/// <summary>
/// 12. Bảng BatchTransfers - Lịch sử bàn giao / phân phối lô nông sản
/// </summary>
[Table("BatchTransfers")]
public class BatchTransfer
{
    [Key]
    public int TransferId { get; set; }

    public int BatchId { get; set; }

    public int FromOrganizationId { get; set; }

    public int ToOrganizationId { get; set; }

    [StringLength(450)]
    public string? ConfirmedBy { get; set; }

    public DateTime TransferDate { get; set; } = DateTime.Now;

    public DateTime? ReceivedDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Quantity { get; set; }

    [Required]
    [StringLength(30)]
    public string Unit { get; set; } = "Kg";

    [Required]
    [StringLength(50)]
    public string Status { get; set; } = "Đang vận chuyển";

    [StringLength(500)]
    public string? DeliveryNote { get; set; }

    public Batch? Batch { get; set; }
    public Organization? FromOrganization { get; set; }
    public Organization? ToOrganization { get; set; }
    public AppUser? Confirmer { get; set; }
    public ICollection<RecallRecipient> RecallRecipients { get; set; } = new List<RecallRecipient>();
}

/// <summary>
/// 13. Bảng BatchAlerts - Cảnh báo sự cố chất lượng lô nông sản
/// </summary>
[Table("BatchAlerts")]
public class BatchAlert
{
    [Key]
    public int AlertId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    public int? InspectionId { get; set; }

    public int? InspectorOrganizationId { get; set; }

    [Required]
    [StringLength(100)]
    public string AlertType { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string Severity { get; set; } = "Cao";

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề cảnh báo")]
    [StringLength(250)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập nội dung cảnh báo")]
    [StringLength(1500)]
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    public string Status { get; set; } = "Mới phát sinh";

    public DateTime? ResolvedAt { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Creator { get; set; }
    public QualityInspection? Inspection { get; set; }
    public Organization? InspectorOrganization { get; set; }
}

/// <summary>
/// 14. Bảng RecallCases - Hồ sơ lệnh thu hồi lô nông sản lỗi
/// </summary>
[Table("RecallCases")]
public class RecallCase
{
    [Key]
    public int RecallId { get; set; }

    public int BatchId { get; set; }

    [Required]
    [StringLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập lý do thu hồi")]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;

    public DateTime StartDate { get; set; } = DateTime.Now;

    [Required]
    [StringLength(50)]
    public string Status { get; set; } = "Đang thu hồi";

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime? CompletedAt { get; set; }

    public Batch? Batch { get; set; }
    public AppUser? Creator { get; set; }
    public ICollection<RecallRecipient> RecallRecipients { get; set; } = new List<RecallRecipient>();
}

/// <summary>
/// 15. Bảng RecallRecipients - Đơn vị phân phối tiếp nhận lệnh thu hồi
/// </summary>
[Table("RecallRecipients")]
public class RecallRecipient
{
    [Key]
    public int RecallRecipientId { get; set; }

    public int RecallId { get; set; }

    public int OrganizationId { get; set; }

    public int TransferId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal AffectedQuantity { get; set; }

    [Required]
    [StringLength(50)]
    public string Status { get; set; } = "Đã gửi thông báo";

    public DateTime? NotifiedAt { get; set; } = DateTime.Now;

    public DateTime? ConfirmedAt { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public RecallCase? RecallCase { get; set; }
    public Organization? Organization { get; set; }
    public BatchTransfer? Transfer { get; set; }
}

/// <summary>
/// 16. Bảng UserScanHistories - Lịch sử quét mã QR sản phẩm của khách hàng đã đăng nhập
/// </summary>
[Table("UserScanHistories")]
public class UserScanHistory
{
    [Key]
    public int ScanHistoryId { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    public int BatchId { get; set; }

    public int? QRCodeId { get; set; }

    [StringLength(100)]
    public string? QRToken { get; set; }

    public DateTime ScannedAt { get; set; } = DateTime.Now;

    public AppUser? User { get; set; }
    public Batch? Batch { get; set; }
    public BatchQRCode? QRCode { get; set; }
}