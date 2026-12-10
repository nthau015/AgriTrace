namespace AgriTraceSystem.Models;

public class HomeLandingViewModel
{
    public int TotalBatches { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrganizations { get; set; }
    public int VerifiedInspections { get; set; }
    public int ActiveRecallsCount { get; set; }
    public List<ProductCategory> Categories { get; set; } = new();
    public List<Product> FeaturedProducts { get; set; } = new();
    public List<Batch> LatestBatches { get; set; } = new();
    public List<RecallCase> ActiveRecalls { get; set; } = new();
    public List<Organization> FeaturedProducers { get; set; } = new();
}

public class TraceProfileViewModel
{
    public Batch Batch { get; set; } = null!;
    public BatchQRCode? ActiveQRCode { get; set; }
    public string QrSvgMarkup { get; set; } = string.Empty;
    public string PublicTraceUrl { get; set; } = string.Empty;
    public bool IsRecalled { get; set; }
    public RecallCase? ActiveRecall { get; set; }
    public List<BatchAlert> OpenAlerts { get; set; } = new();
    public List<Batch> RelatedBatches { get; set; } = new();
    public List<Product> ProducerOtherProducts { get; set; } = new();
}

public class CatalogListViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<ProductCategory> Categories { get; set; } = new();
    public int? SelectedCategoryId { get; set; }
    public string? SearchKeyword { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalItems { get; set; }
}

public class PartnerProfileViewModel
{
    public Organization Organization { get; set; } = null!;
    public string ProfileQrSvg { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
    public List<Batch> Batches { get; set; } = new();
    public List<CultivationRecord> RecentDiaryEntries { get; set; } = new();
    public int InspectionCount { get; set; }
    public int TransferCount { get; set; }
}

public class AdminDashboardViewModel
{
    public string DatabaseMode { get; set; } = "SQL Server";
    public int TotalProducts { get; set; }
    public int TotalBatches { get; set; }
    public int ActiveQRCodes { get; set; }
    public int TotalScans { get; set; }
    public int TotalOrganizations { get; set; }
    public int TotalUsers { get; set; }
    public int OpenAlertsCount { get; set; }
    public int ActiveRecallsCount { get; set; }
    public decimal TotalHarvestedKg { get; set; }
    public int TotalPackages { get; set; }
    public Dictionary<string, int> BatchesByStatus { get; set; } = new();
    public List<Batch> RecentBatches { get; set; } = new();
    public List<BatchAlert> RecentAlerts { get; set; } = new();
    public List<BatchTransfer> RecentTransfers { get; set; } = new();
}

public class PrintStampViewModel
{
    public Batch Batch { get; set; } = null!;
    public BatchQRCode QRCode { get; set; } = null!;
    public PackagingRecord? LatestPackaging { get; set; }
    public QualityInspection? LatestPassedInspection { get; set; }
    public string QrSvgMarkup { get; set; } = string.Empty;
    public int StampCopies { get; set; } = 6;
}
