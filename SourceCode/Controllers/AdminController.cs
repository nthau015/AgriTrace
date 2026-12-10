using System.Security.Claims;
using System.Text;
using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using AgriTraceSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

[Authorize]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly DatabaseRuntimeInfo _dbInfo;

    public AdminController(ApplicationDbContext db, DatabaseRuntimeInfo dbInfo)
    {
        _db = db;
        _dbInfo = dbInfo;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "a1000001-8936-4000-a001-000000000001";

    private async Task LoadCommonDropdownsAsync()
    {
        ViewBag.Categories = await _db.ProductCategories.OrderBy(c => c.CategoryName).ToListAsync();
        ViewBag.Products = await _db.Products.OrderBy(p => p.ProductName).ToListAsync();
        ViewBag.Organizations = await _db.Organizations.Where(o => o.IsActive).OrderBy(o => o.OrganizationName).ToListAsync();
        ViewBag.Batches = await _db.Batches
            .Include(b => b.Product)
            .Include(b => b.Producer)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();
        ViewBag.OpenAlertsBadge = await _db.BatchAlerts.CountAsync(a => a.Status != "Đã giải quyết");
        ViewBag.ActiveRecallsBadge = await _db.RecallCases.CountAsync(r => r.Status == "Đang thu hồi");
    }

    private void RecordBatchStatusChange(Batch batch, string newStatus, string reason)
    {
        if (string.Equals(batch.Status, newStatus, StringComparison.OrdinalIgnoreCase))
            return;

        _db.BatchStatusHistories.Add(new BatchStatusHistory
        {
            BatchId = batch.BatchId,
            ChangedBy = CurrentUserId,
            OldStatus = batch.Status,
            NewStatus = newStatus,
            ChangedAt = DateTime.Now,
            Reason = reason
        });
        batch.Status = newStatus;
    }

    private async Task<string> GenerateUniqueQrTokenAsync(int batchId)
    {
        string baseToken = $"VN-AT-893{batchId:D3}";
        if (!await _db.BatchQRCodes.AnyAsync(q => q.QRToken == baseToken))
            return baseToken;

        string candidate;
        do
        {
            candidate = $"VN-AT-{batchId:D3}{Random.Shared.Next(100, 999)}";
        }
        while (await _db.BatchQRCodes.AnyAsync(q => q.QRToken == candidate));

        return candidate;
    }

    // 1. TỔNG QUAN & BÁO CÁO (Tất cả vai trò nội bộ đều xem được)
    [Authorize(Roles = "Admin,Producer,Packager,Inspector,Distributor")]
    public async Task<IActionResult> Dashboard()
    {
        await LoadCommonDropdownsAsync();

        var allBatches = await _db.Batches
            .Include(b => b.Product)
            .Include(b => b.Producer)
            .Include(b => b.BatchQRCodes)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var vm = new AdminDashboardViewModel
        {
            DatabaseMode = _dbInfo.ModeDescription,
            TotalProducts = await _db.Products.CountAsync(),
            TotalBatches = allBatches.Count,
            ActiveQRCodes = await _db.BatchQRCodes.CountAsync(q => q.IsActive),
            TotalScans = await _db.BatchQRCodes.SumAsync(q => (int?)q.ScanCount) ?? 0,
            TotalOrganizations = await _db.Organizations.CountAsync(),
            TotalUsers = await _db.Users.CountAsync(),
            OpenAlertsCount = await _db.BatchAlerts.CountAsync(a => a.Status != "Đã giải quyết"),
            ActiveRecallsCount = await _db.RecallCases.CountAsync(r => r.Status == "Đang thu hồi"),
            TotalHarvestedKg = await _db.HarvestRecords.SumAsync(h => (decimal?)h.Quantity) ?? 0m,
            TotalPackages = await _db.PackagingRecords.SumAsync(p => (int?)p.PackageCount) ?? 0,
            BatchesByStatus = allBatches
                .GroupBy(b => b.Status)
                .ToDictionary(g => g.Key, g => g.Count()),
            RecentBatches = allBatches.Take(6).ToList(),
            RecentAlerts = await _db.BatchAlerts
                .Include(a => a.Batch)
                    .ThenInclude(b => b!.Product)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToListAsync(),
            RecentTransfers = await _db.BatchTransfers
                .Include(t => t.Batch)
                    .ThenInclude(b => b!.Product)
                .Include(t => t.FromOrganization)
                .Include(t => t.ToOrganization)
                .OrderByDescending(t => t.TransferDate)
                .Take(5)
                .ToListAsync()
        };

        return View(vm);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Producer,Packager,Inspector,Distributor")]
    public async Task<IActionResult> ExportSummaryCsv()
    {
        var batches = await _db.Batches
            .Include(b => b.Product)
                .ThenInclude(p => p!.Category)
            .Include(b => b.Producer)
            .Include(b => b.BatchQRCodes)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("Mã Lô,Tên Sản Phẩm,Ngành Hàng,Đơn Vị Sản Xuất,Ngày Bắt Đầu,Ngày Thu Hoạch,Sản Lượng,Đơn Vị,Trạng Thái,Mã Tem Truy Xuất,Lượt Quét");
        foreach (var b in batches)
        {
            var qr = b.BatchQRCodes.FirstOrDefault(q => q.IsActive);
            string harvestDate = b.HarvestDate?.ToString("dd/MM/yyyy") ?? "Chưa thu hoạch";
            sb.AppendLine($"\"{b.BatchCode}\",\"{b.Product?.ProductName}\",\"{b.Product?.Category?.CategoryName}\",\"{b.Producer?.OrganizationName}\",\"{b.ProductionDate:dd/MM/yyyy}\",\"{harvestDate}\",\"{b.InitialQuantity}\",\"{b.Unit}\",\"{b.Status}\",\"{qr?.QRToken ?? "Chưa kích hoạt"}\",\"{qr?.ScanCount ?? 0}\"");
        }

        var preamble = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(sb.ToString());
        return File(preamble.Concat(body).ToArray(), "text/csv; charset=utf-8", $"BaoCao_LoHang_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }

    // 2. NGÀNH HÀNG / DANH MỤC (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Categories()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.ProductCategories
            .Include(c => c.Products)
            .OrderBy(c => c.CategoryId)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveCategory(int categoryId, string categoryName, string? description)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            TempData["Error"] = "Tên ngành hàng không được để trống.";
            return RedirectToAction(nameof(Categories));
        }

        if (categoryId == 0)
        {
            _db.ProductCategories.Add(new ProductCategory
            {
                CategoryName = categoryName.Trim(),
                Description = description?.Trim()
            });
            TempData["Success"] = $"Đã thêm nhóm ngành hàng '{categoryName.Trim()}'.";
        }
        else
        {
            var cat = await _db.ProductCategories.FindAsync(categoryId);
            if (cat != null)
            {
                cat.CategoryName = categoryName.Trim();
                cat.Description = description?.Trim();
                TempData["Success"] = $"Đã cập nhật nhóm ngành hàng '{categoryName.Trim()}'.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        if (await _db.Products.AnyAsync(p => p.CategoryId == id))
        {
            TempData["Error"] = "Không thể xóa nhóm ngành hàng đang có sản phẩm trực thuộc.";
            return RedirectToAction(nameof(Categories));
        }

        var cat = await _db.ProductCategories.FindAsync(id);
        if (cat != null)
        {
            _db.ProductCategories.Remove(cat);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa nhóm ngành hàng.";
        }
        return RedirectToAction(nameof(Categories));
    }

    // 3. QUẢN LÝ SẢN PHẨM (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Products()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Batches)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.ProductId)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveProduct(int productId, string productName, int categoryId, string unit,
        decimal referencePrice, string? certificationStandard, string? imageUrl, string? storageGuide, string? description, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            TempData["Error"] = "Vui lòng nhập tên sản phẩm.";
            return RedirectToAction(nameof(Products));
        }

        if (referencePrice < 0) referencePrice = 0;
        string defaultImg = string.IsNullOrWhiteSpace(imageUrl) ? "/images/products/buoi-da-xanh.svg" : imageUrl.Trim();

        if (productId == 0)
        {
            _db.Products.Add(new Product
            {
                ProductName = productName.Trim(),
                CategoryId = categoryId,
                Unit = string.IsNullOrWhiteSpace(unit) ? "Kg" : unit.Trim(),
                ReferencePrice = referencePrice,
                CertificationStandard = string.IsNullOrWhiteSpace(certificationStandard) ? "VietGAP" : certificationStandard.Trim(),
                ImageUrl = defaultImg,
                StorageGuide = storageGuide?.Trim(),
                Description = description?.Trim(),
                IsActive = true
            });
            TempData["Success"] = $"Đã thêm sản phẩm '{productName.Trim()}'.";
        }
        else
        {
            var prod = await _db.Products.FindAsync(productId);
            if (prod != null)
            {
                prod.ProductName = productName.Trim();
                prod.CategoryId = categoryId;
                prod.Unit = string.IsNullOrWhiteSpace(unit) ? "Kg" : unit.Trim();
                prod.ReferencePrice = referencePrice;
                prod.CertificationStandard = certificationStandard?.Trim();
                prod.ImageUrl = defaultImg;
                prod.StorageGuide = storageGuide?.Trim();
                prod.Description = description?.Trim();
                prod.IsActive = isActive;
                TempData["Success"] = $"Đã cập nhật sản phẩm '{productName.Trim()}'.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var prod = await _db.Products.FindAsync(id);
        if (prod == null) return RedirectToAction(nameof(Products));

        if (await _db.Batches.AnyAsync(b => b.ProductId == id))
        {
            prod.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Warning"] = $"Sản phẩm '{prod.ProductName}' đã phát sinh lô truy xuất nên được chuyển sang trạng thái 'Ngừng kinh doanh' để lưu giữ lịch sử.";
            return RedirectToAction(nameof(Products));
        }

        _db.Products.Remove(prod);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa sản phẩm '{prod.ProductName}'.";
        return RedirectToAction(nameof(Products));
    }

    // 4. QUẢN LÝ DOANH NGHIỆP & ĐỐI TÁC (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Organizations()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.Organizations
            .Include(o => o.ProducedBatches)
            .Include(o => o.Users)
            .OrderByDescending(o => o.IsActive)
            .ThenBy(o => o.OrganizationId)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveOrganization(int organizationId, string organizationName, string organizationType,
        string address, string phoneNumber, string email, string? description, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(organizationName) || string.IsNullOrWhiteSpace(address))
        {
            TempData["Error"] = "Tên đơn vị và địa chỉ không được để trống.";
            return RedirectToAction(nameof(Organizations));
        }

        if (organizationId == 0)
        {
            _db.Organizations.Add(new Organization
            {
                OrganizationName = organizationName.Trim(),
                OrganizationType = (organizationType ?? "Cơ sở sản xuất").Trim(),
                Address = address.Trim(),
                PhoneNumber = (phoneNumber ?? "").Trim(),
                Email = (email ?? "").Trim(),
                Description = description?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.Now
            });
            TempData["Success"] = $"Đã thêm đơn vị '{organizationName.Trim()}'.";
        }
        else
        {
            var org = await _db.Organizations.FindAsync(organizationId);
            if (org != null)
            {
                org.OrganizationName = organizationName.Trim();
                org.OrganizationType = (organizationType ?? org.OrganizationType).Trim();
                org.Address = address.Trim();
                org.PhoneNumber = (phoneNumber ?? "").Trim();
                org.Email = (email ?? "").Trim();
                org.Description = description?.Trim();
                org.IsActive = isActive;
                TempData["Success"] = $"Đã cập nhật thông tin '{organizationName.Trim()}'.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Organizations));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteOrganization(int id)
    {
        var org = await _db.Organizations.FindAsync(id);
        if (org == null) return RedirectToAction(nameof(Organizations));

        bool hasRefs = await _db.Batches.AnyAsync(b => b.ProducerId == id)
                       || await _db.Users.AnyAsync(u => u.OrganizationId == id)
                       || await _db.BatchTransfers.AnyAsync(t => t.FromOrganizationId == id || t.ToOrganizationId == id);

        if (hasRefs)
        {
            org.IsActive = false;
            await _db.SaveChangesAsync();
            TempData["Warning"] = $"Đơn vị '{org.OrganizationName}' đang có hồ sơ liên kết nên được chuyển sang trạng thái tạm ngừng hoạt động.";
            return RedirectToAction(nameof(Organizations));
        }

        _db.Organizations.Remove(org);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã xóa đơn vị '{org.OrganizationName}'.";
        return RedirectToAction(nameof(Organizations));
    }

    // 5. THÀNH VIÊN & PHÂN QUYỀN (Chỉ Admin)
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users()
    {
        await LoadCommonDropdownsAsync();
        var users = await _db.Users
            .Include(u => u.Organization)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync();
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SaveUser(string? userId, string fullName, string email, string phoneNumber,
        string role, int organizationId, string? password)
    {
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên và Email.";
            return RedirectToAction(nameof(Users));
        }

        string normalizedEmail = email.Trim().ToLower();

        if (string.IsNullOrWhiteSpace(userId))
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail))
            {
                TempData["Error"] = $"Email '{email.Trim()}' đã được sử dụng.";
                return RedirectToAction(nameof(Users));
            }

            _db.Users.Add(new AppUser
            {
                UserId = Guid.NewGuid().ToString(),
                FullName = fullName.Trim(),
                Email = email.Trim(),
                PhoneNumber = (phoneNumber ?? "").Trim(),
                Role = string.IsNullOrWhiteSpace(role) ? "Producer" : role.Trim(),
                OrganizationId = organizationId,
                PasswordHash = PasswordHelper.HashPassword(string.IsNullOrWhiteSpace(password) ? "123456" : password),
                IsActive = true,
                CreatedAt = DateTime.Now
            });
            TempData["Success"] = $"Đã tạo tài khoản '{fullName.Trim()}'.";
        }
        else
        {
            if (await _db.Users.AnyAsync(u => u.UserId != userId && u.Email.ToLower() == normalizedEmail))
            {
                TempData["Error"] = $"Email '{email.Trim()}' đã thuộc về một tài khoản khác.";
                return RedirectToAction(nameof(Users));
            }

            var u = await _db.Users.FindAsync(userId);
            if (u != null)
            {
                u.FullName = fullName.Trim();
                u.Email = email.Trim();
                u.PhoneNumber = (phoneNumber ?? "").Trim();
                u.Role = string.IsNullOrWhiteSpace(role) ? u.Role : role.Trim();
                u.OrganizationId = organizationId;
                if (!string.IsNullOrWhiteSpace(password))
                    u.PasswordHash = PasswordHelper.HashPassword(password);
                TempData["Success"] = $"Đã cập nhật tài khoản '{fullName.Trim()}'.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ToggleUserStatus(string userId)
    {
        if (userId == CurrentUserId)
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Users));
        }

        var u = await _db.Users.FindAsync(userId);
        if (u != null)
        {
            u.IsActive = !u.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã chuyển trạng thái tài khoản '{u.FullName}' sang {(u.IsActive ? "Hoạt động" : "Tạm khóa")}.";
        }
        return RedirectToAction(nameof(Users));
    }

    // 6. QUẢN LÝ LÔ HÀNG (Xem chi tiết: Tất cả; Tạo/sửa/chuyển trạng thái lô: Admin, Producer)
    [Authorize(Roles = "Admin,Producer,Packager,Inspector,Distributor")]
    public async Task<IActionResult> Batches(string? statusFilter)
    {
        await LoadCommonDropdownsAsync();
        var query = _db.Batches
            .Include(b => b.Product)
            .Include(b => b.Producer)
            .Include(b => b.BatchQRCodes)
            .Include(b => b.CultivationRecords)
            .Include(b => b.PackagingRecords)
            .Include(b => b.QualityInspections)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(statusFilter))
            query = query.Where(b => b.Status == statusFilter);

        ViewBag.StatusFilter = statusFilter;
        var list = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        return View(list);
    }

    [Authorize(Roles = "Admin,Producer,Packager,Inspector,Distributor")]
    public async Task<IActionResult> BatchDetails(int id)
    {
        await LoadCommonDropdownsAsync();
        var batch = await _db.Batches
            .Include(b => b.Product)
                .ThenInclude(p => p!.Category)
            .Include(b => b.Producer)
            .Include(b => b.Creator)
            .Include(b => b.ParentBatch)
            .Include(b => b.CultivationRecords.OrderByDescending(c => c.ActivityDate))
                .ThenInclude(c => c.Performer)
            .Include(b => b.HarvestRecords.OrderByDescending(h => h.HarvestDate))
                .ThenInclude(h => h.Performer)
            .Include(b => b.PackagingRecords.OrderByDescending(p => p.PackagingDate))
                .ThenInclude(p => p.Performer)
            .Include(b => b.BatchQRCodes)
            .Include(b => b.QualityInspections.OrderByDescending(i => i.InspectionDate))
                .ThenInclude(i => i.InspectorOrganization)
            .Include(b => b.BatchTransfers.OrderByDescending(t => t.TransferDate))
                .ThenInclude(t => t.FromOrganization)
            .Include(b => b.BatchTransfers)
                .ThenInclude(t => t.ToOrganization)
            .Include(b => b.StatusHistories.OrderByDescending(s => s.ChangedAt))
                .ThenInclude(s => s.Changer)
            .Include(b => b.BatchAlerts)
            .Include(b => b.RecallCases)
                .ThenInclude(r => r.RecallRecipients)
                    .ThenInclude(rr => rr.Organization)
            .FirstOrDefaultAsync(b => b.BatchId == id);

        if (batch == null) return NotFound();

        var activeQr = batch.BatchQRCodes.FirstOrDefault(q => q.IsActive);
        string traceUrl = $"{Request.Scheme}://{Request.Host}/Trace/Batch/{activeQr?.QRToken ?? batch.BatchCode}";
        ViewBag.QrSvg = QrCodeSvgGenerator.GenerateSvg(traceUrl);
        ViewBag.TraceUrl = traceUrl;

        return View(batch);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> SaveBatch(int batchId, string? batchCode, int productId, int producerId,
        DateTime productionDate, DateTime? expectedHarvestDate, decimal initialQuantity, string unit,
        string? originDescription, int? parentBatchId, bool issueQrImmediately = true)
    {
        if (initialQuantity <= 0)
        {
            TempData["Error"] = "Sản lượng dự kiến của lô hàng phải lớn hơn 0.";
            return RedirectToAction(nameof(Batches));
        }

        var prod = await _db.Products.FindAsync(productId);
        string finalUnit = !string.IsNullOrWhiteSpace(unit) ? unit.Trim() : (prod?.Unit ?? "Kg");

        if (batchId == 0)
        {
            string generatedCode = string.IsNullOrWhiteSpace(batchCode)
                ? $"LOT-{DateTime.Now:yyMMdd}-{Random.Shared.Next(100, 999)}"
                : batchCode.Trim().ToUpper();

            if (await _db.Batches.AnyAsync(b => b.BatchCode == generatedCode))
            {
                TempData["Error"] = $"Mã lô '{generatedCode}' đã tồn tại.";
                return RedirectToAction(nameof(Batches));
            }

            var newBatch = new Batch
            {
                BatchCode = generatedCode,
                ProductId = productId,
                ProducerId = producerId,
                CreatedBy = CurrentUserId,
                ProductionDate = productionDate == default ? DateTime.Now : productionDate,
                ExpectedHarvestDate = expectedHarvestDate,
                InitialQuantity = initialQuantity,
                Unit = finalUnit,
                OriginDescription = originDescription?.Trim(),
                Status = "Đang canh tác",
                CreatedAt = DateTime.Now,
                ParentBatchId = parentBatchId > 0 ? parentBatchId : null
            };

            _db.Batches.Add(newBatch);
            await _db.SaveChangesAsync();

            _db.BatchStatusHistories.Add(new BatchStatusHistory
            {
                BatchId = newBatch.BatchId,
                ChangedBy = CurrentUserId,
                OldStatus = null,
                NewStatus = "Đang canh tác",
                ChangedAt = DateTime.Now,
                Reason = "Khởi tạo lô sản xuất mới"
            });

            if (issueQrImmediately)
            {
                string token = await GenerateUniqueQrTokenAsync(newBatch.BatchId);
                _db.BatchQRCodes.Add(new BatchQRCode
                {
                    BatchId = newBatch.BatchId,
                    CreatedBy = CurrentUserId,
                    QRToken = token,
                    QRUrl = $"/Trace/Batch/{token}",
                    CreatedAt = DateTime.Now,
                    IsActive = true
                });
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã khởi tạo lô hàng '{newBatch.BatchCode}' thành công.";
            return RedirectToAction(nameof(BatchDetails), new { id = newBatch.BatchId });
        }
        else
        {
            var batch = await _db.Batches.FindAsync(batchId);
            if (batch != null)
            {
                batch.ProductId = productId;
                batch.ProducerId = producerId;
                batch.ProductionDate = productionDate;
                batch.ExpectedHarvestDate = expectedHarvestDate;
                batch.InitialQuantity = initialQuantity;
                batch.Unit = finalUnit;
                batch.OriginDescription = originDescription?.Trim();
                batch.ParentBatchId = parentBatchId > 0 && parentBatchId != batchId ? parentBatchId : null;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Đã cập nhật thông tin lô '{batch.BatchCode}'.";
            }
            return RedirectToAction(nameof(BatchDetails), new { id = batchId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> ChangeBatchStatus(int batchId, string newStatus, string reason)
    {
        var batch = await _db.Batches.FindAsync(batchId);
        if (batch != null && !string.IsNullOrWhiteSpace(newStatus))
        {
            RecordBatchStatusChange(batch, newStatus.Trim(), string.IsNullOrWhiteSpace(reason) ? "Cập nhật trạng thái điều phối" : reason.Trim());
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã chuyển trạng thái lô '{batch.BatchCode}' sang '{newStatus.Trim()}'.";
        }
        return RedirectToAction(nameof(BatchDetails), new { id = batchId });
    }

    // 7. QUẢN LÝ LÔ TEM & CHỐNG GIẢ (Admin, Packager)
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> QRCodes()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.BatchQRCodes
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Product)
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Producer)
            .Include(q => q.Creator)
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> GenerateQRCode(int batchId, string? customToken)
    {
        var batch = await _db.Batches.FindAsync(batchId);
        if (batch == null) return RedirectToAction(nameof(QRCodes));

        string token = string.IsNullOrWhiteSpace(customToken)
            ? await GenerateUniqueQrTokenAsync(batch.BatchId)
            : customToken.Trim().ToUpper();

        if (await _db.BatchQRCodes.AnyAsync(q => q.QRToken == token))
        {
            TempData["Error"] = $"Mã tem '{token}' đã tồn tại.";
            return RedirectToAction(nameof(QRCodes));
        }

        var oldCodes = await _db.BatchQRCodes.Where(q => q.BatchId == batchId && q.IsActive).ToListAsync();
        foreach (var old in oldCodes)
            old.IsActive = false;

        _db.BatchQRCodes.Add(new BatchQRCode
        {
            BatchId = batchId,
            CreatedBy = CurrentUserId,
            QRToken = token,
            QRUrl = $"/Trace/Batch/{token}",
            CreatedAt = DateTime.Now,
            IsActive = true
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã kích hoạt mã tem mới '{token}' cho lô {batch.BatchCode}.";
        return RedirectToAction(nameof(QRCodes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> ToggleQRCode(int id)
    {
        var qr = await _db.BatchQRCodes.Include(q => q.Batch).FirstOrDefaultAsync(q => q.QRCodeId == id);
        if (qr != null)
        {
            qr.IsActive = !qr.IsActive;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Mã tem '{qr.QRToken}' đã {(qr.IsActive ? "được kích hoạt lại" : "bị khóa từ xa")}.";
        }
        return RedirectToAction(nameof(QRCodes));
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> PrintStamp(int id, int copies = 6)
    {
        var qr = await _db.BatchQRCodes
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Product)
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Producer)
            .Include(q => q.Batch)
                .ThenInclude(b => b!.PackagingRecords)
            .Include(q => q.Batch)
                .ThenInclude(b => b!.QualityInspections)
            .FirstOrDefaultAsync(q => q.QRCodeId == id);

        if (qr == null || qr.Batch == null) return NotFound();

        string fullUrl = $"{Request.Scheme}://{Request.Host}/Trace/Batch/{qr.QRToken}";
        var vm = new PrintStampViewModel
        {
            Batch = qr.Batch,
            QRCode = qr,
            LatestPackaging = qr.Batch.PackagingRecords.OrderByDescending(p => p.PackagingDate).FirstOrDefault(),
            LatestPassedInspection = qr.Batch.QualityInspections.Where(i => i.Result == "Đạt").OrderByDescending(i => i.InspectionDate).FirstOrDefault(),
            QrSvgMarkup = QrCodeSvgGenerator.GenerateSvg(fullUrl),
            StampCopies = Math.Clamp(copies, 1, 24)
        };

        return View(vm);
    }

    // 8. NHẬT KÝ CANH TÁC (Admin, Producer)
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> Cultivation(int? batchId)
    {
        await LoadCommonDropdownsAsync();
        var query = _db.CultivationRecords
            .Include(c => c.Batch)
                .ThenInclude(b => b!.Product)
            .Include(c => c.Batch)
                .ThenInclude(b => b!.Producer)
            .Include(c => c.Performer)
            .AsQueryable();

        if (batchId.HasValue && batchId.Value > 0)
            query = query.Where(c => c.BatchId == batchId.Value);

        ViewBag.SelectedBatchId = batchId;
        var list = await query.OrderByDescending(c => c.ActivityDate).ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> SaveCultivation(int cultivationRecordId, int batchId, string activityType,
        DateTime activityDate, string materialsUsed, string? description, string? notes)
    {
        if (string.IsNullOrWhiteSpace(activityType) || string.IsNullOrWhiteSpace(materialsUsed))
        {
            TempData["Error"] = "Vui lòng nhập tên công việc và vật tư sử dụng.";
            return RedirectToAction(nameof(Cultivation), new { batchId });
        }

        if (cultivationRecordId == 0)
        {
            _db.CultivationRecords.Add(new CultivationRecord
            {
                BatchId = batchId,
                PerformedBy = CurrentUserId,
                ActivityType = activityType.Trim(),
                ActivityDate = activityDate == default ? DateTime.Now : activityDate,
                MaterialsUsed = materialsUsed.Trim(),
                Description = description?.Trim(),
                Notes = notes?.Trim()
            });
            TempData["Success"] = $"Đã lưu nhật ký '{activityType.Trim()}'.";
        }
        else
        {
            var rec = await _db.CultivationRecords.FindAsync(cultivationRecordId);
            if (rec != null)
            {
                rec.BatchId = batchId;
                rec.ActivityType = activityType.Trim();
                rec.ActivityDate = activityDate;
                rec.MaterialsUsed = materialsUsed.Trim();
                rec.Description = description?.Trim();
                rec.Notes = notes?.Trim();
                TempData["Success"] = $"Đã cập nhật nhật ký '{activityType.Trim()}'.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Cultivation), new { batchId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> DeleteCultivation(int id)
    {
        var rec = await _db.CultivationRecords.FindAsync(id);
        if (rec != null)
        {
            int bId = rec.BatchId;
            _db.CultivationRecords.Remove(rec);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa bản ghi nhật ký.";
            return RedirectToAction(nameof(Cultivation), new { batchId = bId });
        }
        return RedirectToAction(nameof(Cultivation));
    }

    // 9. THU HOẠCH (Admin, Producer)
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> Harvests(int? batchId)
    {
        await LoadCommonDropdownsAsync();
        var query = _db.HarvestRecords
            .Include(h => h.Batch)
                .ThenInclude(b => b!.Product)
            .Include(h => h.Performer)
            .AsQueryable();

        if (batchId.HasValue && batchId.Value > 0)
            query = query.Where(h => h.BatchId == batchId.Value);

        ViewBag.SelectedBatchId = batchId;
        return View(await query.OrderByDescending(h => h.HarvestDate).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> SaveHarvest(int harvestRecordId, int batchId, DateTime harvestDate,
        decimal quantity, string unit, string? notes)
    {
        if (quantity <= 0)
        {
            TempData["Error"] = "Sản lượng thu hoạch phải lớn hơn 0.";
            return RedirectToAction(nameof(Harvests));
        }

        var batch = await _db.Batches.FindAsync(batchId);
        if (batch == null) return RedirectToAction(nameof(Harvests));

        string finalUnit = string.IsNullOrWhiteSpace(unit) ? batch.Unit : unit.Trim();

        if (harvestRecordId == 0)
        {
            var dt = harvestDate == default ? DateTime.Now : harvestDate;
            _db.HarvestRecords.Add(new HarvestRecord
            {
                BatchId = batchId,
                PerformedBy = CurrentUserId,
                HarvestDate = dt,
                Quantity = quantity,
                Unit = finalUnit,
                Notes = notes?.Trim()
            });

            batch.HarvestDate = dt;
            if (batch.Status == "Đang canh tác")
            {
                RecordBatchStatusChange(batch, "Đã thu hoạch", $"Ghi nhận thu hoạch {quantity:N0} {finalUnit}");
            }
            TempData["Success"] = $"Đã ghi nhận thu hoạch lô '{batch.BatchCode}'.";
        }
        else
        {
            var rec = await _db.HarvestRecords.FindAsync(harvestRecordId);
            if (rec != null)
            {
                rec.HarvestDate = harvestDate;
                rec.Quantity = quantity;
                rec.Unit = finalUnit;
                rec.Notes = notes?.Trim();
                batch.HarvestDate = harvestDate;
                TempData["Success"] = "Đã cập nhật đợt thu hoạch.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Harvests));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Producer")]
    public async Task<IActionResult> DeleteHarvest(int id)
    {
        var rec = await _db.HarvestRecords.FindAsync(id);
        if (rec != null)
        {
            _db.HarvestRecords.Remove(rec);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa bản ghi thu hoạch.";
        }
        return RedirectToAction(nameof(Harvests));
    }

    // 10. SƠ CHẾ & ĐÓNG GÓI (Admin, Packager)
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> Packaging(int? batchId)
    {
        await LoadCommonDropdownsAsync();
        var query = _db.PackagingRecords
            .Include(p => p.Batch)
                .ThenInclude(b => b!.Product)
            .Include(p => p.Batch)
                .ThenInclude(b => b!.BatchQRCodes)
            .Include(p => p.Performer)
            .AsQueryable();

        if (batchId.HasValue && batchId.Value > 0)
            query = query.Where(p => p.BatchId == batchId.Value);

        ViewBag.SelectedBatchId = batchId;
        return View(await query.OrderByDescending(p => p.PackagingDate).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> SavePackaging(int packagingRecordId, int batchId, DateTime packagingDate,
        string packageType, int quantity, int packageCount, string? notes, bool autoGenerateQr = true)
    {
        if (string.IsNullOrWhiteSpace(packageType) || quantity <= 0 || packageCount <= 0)
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ quy cách bao bì, khối lượng và số kiện lớn hơn 0.";
            return RedirectToAction(nameof(Packaging));
        }

        var batch = await _db.Batches.Include(b => b.BatchQRCodes).FirstOrDefaultAsync(b => b.BatchId == batchId);
        if (batch == null) return RedirectToAction(nameof(Packaging));

        if (packagingRecordId == 0)
        {
            _db.PackagingRecords.Add(new PackagingRecord
            {
                BatchId = batchId,
                PerformedBy = CurrentUserId,
                PackagingDate = packagingDate == default ? DateTime.Now : packagingDate,
                PackageType = packageType.Trim(),
                Quantity = quantity,
                PackageCount = packageCount,
                Notes = notes?.Trim()
            });

            if (batch.Status == "Đang canh tác" || batch.Status == "Đã thu hoạch")
            {
                RecordBatchStatusChange(batch, "Đã đóng gói", $"Hoàn tất đóng gói {packageCount} kiện ({packageType.Trim()})");
            }

            if (autoGenerateQr && !batch.BatchQRCodes.Any(q => q.IsActive))
            {
                string token = await GenerateUniqueQrTokenAsync(batch.BatchId);
                _db.BatchQRCodes.Add(new BatchQRCode
                {
                    BatchId = batchId,
                    CreatedBy = CurrentUserId,
                    QRToken = token,
                    QRUrl = $"/Trace/Batch/{token}",
                    CreatedAt = DateTime.Now,
                    IsActive = true
                });
                TempData["Success"] = $"Đã lưu thông tin đóng gói lô '{batch.BatchCode}' và kích hoạt mã tem '{token}'.";
            }
            else
            {
                TempData["Success"] = $"Đã lưu thông tin đóng gói lô '{batch.BatchCode}'.";
            }
        }
        else
        {
            var rec = await _db.PackagingRecords.FindAsync(packagingRecordId);
            if (rec != null)
            {
                rec.PackagingDate = packagingDate;
                rec.PackageType = packageType.Trim();
                rec.Quantity = quantity;
                rec.PackageCount = packageCount;
                rec.Notes = notes?.Trim();
                TempData["Success"] = "Đã cập nhật hồ sơ đóng gói.";
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Packaging));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Packager")]
    public async Task<IActionResult> DeletePackaging(int id)
    {
        var rec = await _db.PackagingRecords.FindAsync(id);
        if (rec != null)
        {
            _db.PackagingRecords.Remove(rec);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa hồ sơ đóng gói.";
        }
        return RedirectToAction(nameof(Packaging));
    }

    // 11. KIỂM ĐỊNH CHẤT LƯỢNG (Admin, Inspector)
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Inspections()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.QualityInspections
            .Include(i => i.Batch)
                .ThenInclude(b => b!.Product)
            .Include(i => i.InspectorOrganization)
            .Include(i => i.InspectorUser)
            .OrderByDescending(i => i.InspectionDate)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> SaveInspection(int inspectionId, int batchId, int inspectorOrganizationId,
        DateTime inspectionDate, string inspectionType, string result, string details, string? attachmentUrl)
    {
        if (string.IsNullOrWhiteSpace(inspectionType) || string.IsNullOrWhiteSpace(details))
        {
            TempData["Error"] = "Vui lòng nhập loại hình kiểm định và nội dung kết quả.";
            return RedirectToAction(nameof(Inspections));
        }

        var batch = await _db.Batches.FindAsync(batchId);
        if (batch == null) return RedirectToAction(nameof(Inspections));

        if (inspectionId == 0)
        {
            var insp = new QualityInspection
            {
                BatchId = batchId,
                InspectorOrganizationId = inspectorOrganizationId,
                InspectorUserId = CurrentUserId,
                InspectionDate = inspectionDate == default ? DateTime.Now : inspectionDate,
                InspectionType = inspectionType.Trim(),
                Result = string.IsNullOrWhiteSpace(result) ? "Đạt" : result.Trim(),
                Details = details.Trim(),
                AttachmentUrl = attachmentUrl?.Trim()
            };
            _db.QualityInspections.Add(insp);
            await _db.SaveChangesAsync();

            if (insp.Result == "Đạt" && (batch.Status == "Đã đóng gói" || batch.Status == "Đã thu hoạch"))
            {
                RecordBatchStatusChange(batch, "Đạt kiểm định", $"Đạt chứng nhận kiểm định: {inspectionType.Trim()}");
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Đã lưu chứng nhận kiểm định Đạt cho lô '{batch.BatchCode}'.";
            }
            else if (insp.Result == "Không đạt")
            {
                RecordBatchStatusChange(batch, "Cảnh báo sự cố", $"Không đạt kiểm định: {inspectionType.Trim()}");
                _db.BatchAlerts.Add(new BatchAlert
                {
                    BatchId = batchId,
                    CreatedBy = CurrentUserId,
                    InspectionId = insp.InspectionId,
                    InspectorOrganizationId = inspectorOrganizationId,
                    AlertType = "Không đạt chỉ tiêu chất lượng",
                    Severity = "Khẩn cấp",
                    Title = $"Kết quả kiểm nghiệm không đạt — Lô {batch.BatchCode}",
                    Description = details.Trim(),
                    CreatedAt = DateTime.Now,
                    Status = "Mới phát sinh"
                });
                await _db.SaveChangesAsync();
                TempData["Warning"] = $"Kết quả kiểm định Không đạt. Hệ thống đã tự động tạo cảnh báo chất lượng cho lô '{batch.BatchCode}'.";
            }
            else
            {
                TempData["Success"] = "Đã lưu biên bản kiểm định.";
            }
        }
        else
        {
            var insp = await _db.QualityInspections.FindAsync(inspectionId);
            if (insp != null)
            {
                insp.InspectorOrganizationId = inspectorOrganizationId;
                insp.InspectionDate = inspectionDate;
                insp.InspectionType = inspectionType.Trim();
                insp.Result = string.IsNullOrWhiteSpace(result) ? insp.Result : result.Trim();
                insp.Details = details.Trim();
                insp.AttachmentUrl = attachmentUrl?.Trim();
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã cập nhật biên bản kiểm định.";
            }
        }

        return RedirectToAction(nameof(Inspections));
    }

    // 12. VẬN CHUYỂN & PHÂN PHỐI (Admin, Distributor)
    [Authorize(Roles = "Admin,Distributor")]
    public async Task<IActionResult> Transfers()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.BatchTransfers
            .Include(t => t.Batch)
                .ThenInclude(b => b!.Product)
            .Include(t => t.FromOrganization)
            .Include(t => t.ToOrganization)
            .Include(t => t.Confirmer)
            .Include(t => t.RecallRecipients)
            .OrderByDescending(t => t.TransferDate)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Distributor")]
    public async Task<IActionResult> SaveTransfer(int transferId, int batchId, int fromOrganizationId,
        int toOrganizationId, DateTime transferDate, decimal quantity, string unit, string status, string? deliveryNote)
    {
        if (fromOrganizationId == toOrganizationId)
        {
            TempData["Error"] = "Đơn vị xuất giao và đơn vị tiếp nhận không được trùng nhau.";
            return RedirectToAction(nameof(Transfers));
        }

        if (quantity <= 0)
        {
            TempData["Error"] = "Khối lượng vận chuyển phải lớn hơn 0.";
            return RedirectToAction(nameof(Transfers));
        }

        var batch = await _db.Batches.FindAsync(batchId);
        if (batch == null) return RedirectToAction(nameof(Transfers));

        string finalStatus = string.IsNullOrWhiteSpace(status) ? "Đang vận chuyển" : status.Trim();
        bool isBlockedStatus = batch.Status == "Đang thu hồi" || batch.Status == "Đã thu hồi" || batch.Status == "Cảnh báo sự cố";

        if (transferId == 0)
        {
            bool received = finalStatus == "Đã tiếp nhận";
            _db.BatchTransfers.Add(new BatchTransfer
            {
                BatchId = batchId,
                FromOrganizationId = fromOrganizationId,
                ToOrganizationId = toOrganizationId,
                ConfirmedBy = received ? CurrentUserId : null,
                TransferDate = transferDate == default ? DateTime.Now : transferDate,
                ReceivedDate = received ? DateTime.Now : null,
                Quantity = quantity,
                Unit = string.IsNullOrWhiteSpace(unit) ? batch.Unit : unit.Trim(),
                Status = finalStatus,
                DeliveryNote = deliveryNote?.Trim()
            });

            if (!isBlockedStatus)
            {
                RecordBatchStatusChange(batch, "Đang phân phối", $"Xuất giao {quantity:N0} {batch.Unit}");
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã tạo phiếu vận chuyển cho lô '{batch.BatchCode}'.";
        }
        else
        {
            var tr = await _db.BatchTransfers.FindAsync(transferId);
            if (tr != null)
            {
                tr.FromOrganizationId = fromOrganizationId;
                tr.ToOrganizationId = toOrganizationId;
                tr.TransferDate = transferDate;
                tr.Quantity = quantity;
                tr.Unit = string.IsNullOrWhiteSpace(unit) ? batch.Unit : unit.Trim();
                tr.Status = finalStatus;
                tr.DeliveryNote = deliveryNote?.Trim();
                if (finalStatus == "Đã tiếp nhận" && tr.ReceivedDate == null)
                {
                    tr.ReceivedDate = DateTime.Now;
                    tr.ConfirmedBy = CurrentUserId;
                }
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã cập nhật phiếu vận chuyển.";
            }
        }

        return RedirectToAction(nameof(Transfers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Distributor")]
    public async Task<IActionResult> ConfirmTransfer(int id)
    {
        var tr = await _db.BatchTransfers.Include(t => t.Batch).FirstOrDefaultAsync(t => t.TransferId == id);
        if (tr != null)
        {
            tr.Status = "Đã tiếp nhận";
            tr.ReceivedDate = DateTime.Now;
            tr.ConfirmedBy = CurrentUserId;
            if (tr.Batch != null && tr.Batch.Status != "Đang thu hồi" && tr.Batch.Status != "Đã thu hồi" && tr.Batch.Status != "Cảnh báo sự cố")
            {
                RecordBatchStatusChange(tr.Batch, "Đang phân phối", "Điểm phân phối đã xác nhận tiếp nhận hàng");
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã xác nhận tiếp nhận phiếu giao #{tr.TransferId}.";
        }
        return RedirectToAction(nameof(Transfers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Distributor")]
    public async Task<IActionResult> DeleteTransfer(int id)
    {
        if (await _db.RecallRecipients.AnyAsync(r => r.TransferId == id))
        {
            TempData["Error"] = $"Không thể xóa phiếu giao #{id} vì đang thuộc hồ sơ theo dõi thu hồi sản phẩm.";
            return RedirectToAction(nameof(Transfers));
        }

        var tr = await _db.BatchTransfers.FindAsync(id);
        if (tr != null)
        {
            _db.BatchTransfers.Remove(tr);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã xóa phiếu giao #{id}.";
        }
        return RedirectToAction(nameof(Transfers));
    }

    // 13. CẢNH BÁO & THU HỒI SẢN PHẨM (Cảnh báo & Lệnh thu hồi: Admin, Inspector; Cập nhật điểm nhận thu hồi: Admin, Inspector, Distributor)
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Alerts()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.BatchAlerts
            .Include(a => a.Batch)
                .ThenInclude(b => b!.Product)
            .Include(a => a.Creator)
            .Include(a => a.InspectorOrganization)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> SaveAlert(int batchId, string alertType, string severity, string title, string description)
    {
        if (string.IsNullOrWhiteSpace(alertType) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description))
        {
            TempData["Error"] = "Vui lòng nhập đầy đủ loại cảnh báo, tiêu đề và nội dung chi tiết.";
            return RedirectToAction(nameof(Alerts));
        }

        var batch = await _db.Batches.FindAsync(batchId);
        if (batch == null) return RedirectToAction(nameof(Alerts));

        string sev = string.IsNullOrWhiteSpace(severity) ? "Trung bình" : severity.Trim();

        _db.BatchAlerts.Add(new BatchAlert
        {
            BatchId = batchId,
            CreatedBy = CurrentUserId,
            AlertType = alertType.Trim(),
            Severity = sev,
            Title = title.Trim(),
            Description = description.Trim(),
            CreatedAt = DateTime.Now,
            Status = "Mới phát sinh"
        });

        if ((sev == "Khẩn cấp" || sev == "Cao") && batch.Status != "Đang thu hồi")
        {
            RecordBatchStatusChange(batch, "Cảnh báo sự cố", $"Cảnh báo [{sev}]: {title.Trim()}");
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã ghi nhận cảnh báo cho lô '{batch.BatchCode}'.";
        return RedirectToAction(nameof(Alerts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> ResolveAlert(int id)
    {
        var alert = await _db.BatchAlerts.FindAsync(id);
        if (alert != null)
        {
            alert.Status = "Đã giải quyết";
            alert.ResolvedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã hoàn tất xử lý cảnh báo '{alert.Title}'.";
        }
        return RedirectToAction(nameof(Alerts));
    }

    [Authorize(Roles = "Admin,Inspector,Distributor")]
    public async Task<IActionResult> Recalls()
    {
        await LoadCommonDropdownsAsync();
        var list = await _db.RecallCases
            .Include(r => r.Batch)
                .ThenInclude(b => b!.Product)
            .Include(r => r.Batch)
                .ThenInclude(b => b!.Producer)
            .Include(r => r.Creator)
            .Include(r => r.RecallRecipients)
                .ThenInclude(rr => rr.Organization)
            .Include(r => r.RecallRecipients)
                .ThenInclude(rr => rr.Transfer)
            .OrderByDescending(r => r.StartDate)
            .ToListAsync();
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> CreateRecall(int batchId, string reason, string? notes)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "Vui lòng nhập nguyên nhân kích hoạt thu hồi sản phẩm.";
            return RedirectToAction(nameof(Recalls));
        }

        var batch = await _db.Batches
            .Include(b => b.BatchTransfers)
            .FirstOrDefaultAsync(b => b.BatchId == batchId);

        if (batch == null) return RedirectToAction(nameof(Recalls));

        if (await _db.RecallCases.AnyAsync(r => r.BatchId == batchId && r.Status == "Đang thu hồi"))
        {
            TempData["Warning"] = $"Lô '{batch.BatchCode}' hiện đã có lệnh thu hồi đang hiệu lực.";
            return RedirectToAction(nameof(Recalls));
        }

        var recall = new RecallCase
        {
            BatchId = batchId,
            CreatedBy = CurrentUserId,
            Reason = reason.Trim(),
            StartDate = DateTime.Now,
            Status = "Đang thu hồi",
            Notes = notes?.Trim()
        };

        _db.RecallCases.Add(recall);
        RecordBatchStatusChange(batch, "Đang thu hồi", $"Kích hoạt thu hồi: {reason.Trim()}");
        await _db.SaveChangesAsync();

        int recipientCount = 0;
        foreach (var tr in batch.BatchTransfers)
        {
            _db.RecallRecipients.Add(new RecallRecipient
            {
                RecallId = recall.RecallId,
                OrganizationId = tr.ToOrganizationId,
                TransferId = tr.TransferId,
                AffectedQuantity = tr.Quantity,
                Status = "Đã gửi thông báo",
                NotifiedAt = DateTime.Now,
                Notes = $"Truy vết từ phiếu giao #{tr.TransferId} ngày {tr.TransferDate:dd/MM/yyyy}"
            });
            recipientCount++;
        }

        await _db.SaveChangesAsync();
        TempData["Warning"] = $"Đã phát lệnh thu hồi lô '{batch.BatchCode}' và gửi thông báo tới {recipientCount} đơn vị tiếp nhận.";
        return RedirectToAction(nameof(Recalls));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector,Distributor")]
    public async Task<IActionResult> UpdateRecipientStatus(int recipientId, string status, string? notes)
    {
        var rr = await _db.RecallRecipients.FindAsync(recipientId);
        if (rr != null && !string.IsNullOrWhiteSpace(status))
        {
            rr.Status = status.Trim();
            if (rr.Status != "Đã gửi thông báo" && rr.ConfirmedAt == null)
                rr.ConfirmedAt = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(notes))
                rr.Notes = notes.Trim();
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật tiến độ thu hồi tại điểm phân phối.";
        }
        return RedirectToAction(nameof(Recalls));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> CompleteRecall(int recallId)
    {
        var rc = await _db.RecallCases
            .Include(r => r.Batch)
            .Include(r => r.RecallRecipients)
            .FirstOrDefaultAsync(r => r.RecallId == recallId);

        if (rc != null)
        {
            rc.Status = "Hoàn tất thu hồi";
            rc.CompletedAt = DateTime.Now;
            foreach (var rr in rc.RecallRecipients.Where(x => x.Status == "Đã gửi thông báo"))
            {
                rr.Status = "Đã hoàn trả kho";
                rr.ConfirmedAt = DateTime.Now;
            }
            if (rc.Batch != null)
            {
                RecordBatchStatusChange(rc.Batch, "Đã thu hồi", "Hoàn tất thu hồi sản phẩm trên toàn chuỗi phân phối");
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã hoàn tất đợt thu hồi lô '{rc.Batch?.BatchCode}'.";
        }
        return RedirectToAction(nameof(Recalls));
    }
}