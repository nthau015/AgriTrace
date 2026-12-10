using System.Security.Claims;
using System.Text;
using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using AgriTraceSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

public class TraceController : Controller
{
    private readonly ApplicationDbContext _db;

    public TraceController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Scan()
    {
        var sampleQRCodes = await _db.BatchQRCodes
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Product)
            .Include(q => q.Batch)
                .ThenInclude(b => b!.Producer)
            .Where(q => q.IsActive)
            .OrderBy(q => q.QRCodeId)
            .ToListAsync();

        return View(sampleQRCodes);
    }

    [HttpGet]
    public async Task<IActionResult> Lookup(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            TempData["Error"] = "Vui lòng nhập Mã QR Token hoặc Mã lô nông sản cần tra cứu.";
            return RedirectToAction(nameof(Scan));
        }

        string cleaned = code.Trim();
        if (cleaned.Contains("/Trace/Batch/", StringComparison.OrdinalIgnoreCase))
        {
            var idx = cleaned.LastIndexOf("/Trace/Batch/", StringComparison.OrdinalIgnoreCase);
            cleaned = cleaned[(idx + "/Trace/Batch/".Length)..].Trim('/');
        }

        var qr = await _db.BatchQRCodes.FirstOrDefaultAsync(q => q.QRToken.ToLower() == cleaned.ToLower());
        if (qr != null)
        {
            if (!qr.IsActive)
            {
                TempData["Error"] = $"Cảnh báo: Tem mã QR '{qr.QRToken}' đã bị khóa hoặc thu hồi quyền định danh để chống làm giả!";
                return RedirectToAction(nameof(Scan));
            }
            return RedirectToAction(nameof(Batch), new { id = qr.QRToken });
        }

        var batch = await _db.Batches.FirstOrDefaultAsync(b => b.BatchCode.ToLower() == cleaned.ToLower());
        if (batch != null)
        {
            return RedirectToAction(nameof(Batch), new { id = batch.BatchCode });
        }

        TempData["Error"] = $"Không tìm thấy hồ sơ lô nông sản hoặc mã QR phù hợp với mã '{cleaned}'. Vui lòng kiểm tra lại tem truy xuất!";
        return RedirectToAction(nameof(Scan));
    }

    [HttpGet("/Trace/Batch/{id}")]
    public async Task<IActionResult> Batch(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return RedirectToAction(nameof(Scan));

        string key = id.Trim();
        BatchQRCode? matchedQr = await _db.BatchQRCodes
            .FirstOrDefaultAsync(q => q.QRToken.ToLower() == key.ToLower());

        if (matchedQr != null && !matchedQr.IsActive)
        {
            TempData["Error"] = $"Tem mã QR '{matchedQr.QRToken}' hiện đã ngừng hiệu lực truy xuất.";
            return RedirectToAction(nameof(Scan));
        }

        int? targetBatchId = matchedQr?.BatchId;
        if (targetBatchId == null && int.TryParse(key, out int numericId))
        {
            targetBatchId = numericId;
        }

        var query = _db.Batches
            .Include(b => b.Product)
                .ThenInclude(p => p!.Category)
            .Include(b => b.Producer)
            .Include(b => b.Creator)
            .Include(b => b.ParentBatch)
            .Include(b => b.CultivationRecords)
                .ThenInclude(c => c.Performer)
            .Include(b => b.HarvestRecords)
                .ThenInclude(h => h.Performer)
            .Include(b => b.PackagingRecords)
                .ThenInclude(p => p.Performer)
                    .ThenInclude(u => u!.Organization)
            .Include(b => b.BatchQRCodes)
            .Include(b => b.QualityInspections)
                .ThenInclude(i => i.InspectorOrganization)
            .Include(b => b.QualityInspections)
                .ThenInclude(i => i.InspectorUser)
            .Include(b => b.BatchTransfers)
                .ThenInclude(t => t.FromOrganization)
            .Include(b => b.BatchTransfers)
                .ThenInclude(t => t.ToOrganization)
            .Include(b => b.BatchTransfers)
                .ThenInclude(t => t.Confirmer)
            .Include(b => b.StatusHistories)
                .ThenInclude(s => s.Changer)
            .Include(b => b.BatchAlerts)
            .Include(b => b.RecallCases)
                .ThenInclude(r => r.RecallRecipients)
                    .ThenInclude(rr => rr.Organization);

        Batch? batch = targetBatchId.HasValue
            ? await query.FirstOrDefaultAsync(b => b.BatchId == targetBatchId.Value)
            : await query.FirstOrDefaultAsync(b => b.BatchCode.ToLower() == key.ToLower());

        if (batch == null)
        {
            TempData["Error"] = $"Không tìm thấy thông tin lô nông sản '{key}'.";
            return RedirectToAction(nameof(Scan));
        }

        var activeQr = matchedQr ?? batch.BatchQRCodes.FirstOrDefault(q => q.IsActive);
        if (activeQr != null)
        {
            activeQr.ScanCount += 1;
        }

        // Chỉ lưu lịch sử quét nếu người dùng đã đăng nhập
        if (User.Identity?.IsAuthenticated == true)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId) && await _db.Users.AnyAsync(u => u.UserId == userId))
            {
                var recentRecord = await _db.UserScanHistories
                    .Where(h => h.UserId == userId && h.BatchId == batch.BatchId)
                    .OrderByDescending(h => h.ScannedAt)
                    .FirstOrDefaultAsync();

                if (recentRecord != null && (DateTime.Now - recentRecord.ScannedAt).TotalMinutes < 1)
                {
                    recentRecord.ScannedAt = DateTime.Now;
                    recentRecord.QRCodeId = activeQr?.QRCodeId;
                    recentRecord.QRToken = activeQr?.QRToken ?? batch.BatchCode;
                }
                else
                {
                    _db.UserScanHistories.Add(new UserScanHistory
                    {
                        UserId = userId,
                        BatchId = batch.BatchId,
                        QRCodeId = activeQr?.QRCodeId,
                        QRToken = activeQr?.QRToken ?? batch.BatchCode,
                        ScannedAt = DateTime.Now
                    });
                }
            }
        }

        string tokenOrCode = activeQr?.QRToken ?? batch.BatchCode;

        // 1. Lưu log mỗi lần quét (kể cả khách không đăng nhập)
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = Request.Headers["User-Agent"].ToString();

        _db.QrScanLogs.Add(new QrScanLog
        {
            QrCode = tokenOrCode,
            ScannedAt = DateTime.UtcNow,
            IpAddress = ipAddress,
            UserAgent = userAgent
        });

        await _db.SaveChangesAsync();

        // 2. Kiểm tra dấu hiệu sao chép / làm giả tem QR
        var recentTime = DateTime.UtcNow.AddHours(-24);
        var totalScans = await _db.QrScanLogs.CountAsync(x => x.QrCode == tokenOrCode);
        var distinctIps = await _db.QrScanLogs
            .Where(x => x.QrCode == tokenOrCode && x.ScannedAt >= recentTime)
            .Select(x => x.IpAddress)
            .Distinct()
            .CountAsync();

        ViewBag.TotalQrScans = totalScans;
        ViewBag.ShowFakeWarning = totalScans > 5 || distinctIps > 3;


        string traceUrl = $"{Request.Scheme}://{Request.Host}/Trace/Batch/{tokenOrCode}";
        var activeRecall = batch.RecallCases
            .OrderByDescending(r => r.StartDate)
            .FirstOrDefault(r => r.Status == "Đang thu hồi");

        var vm = new TraceProfileViewModel
        {
            Batch = batch,
            ActiveQRCode = activeQr,
            PublicTraceUrl = traceUrl,
            QrSvgMarkup = QrCodeSvgGenerator.GenerateSvg(traceUrl, activeRecall != null ? "#991B1B" : "#0B3B24"),
            IsRecalled = activeRecall != null || batch.Status == "Đang thu hồi",
            ActiveRecall = activeRecall,
            OpenAlerts = batch.BatchAlerts
                .Where(a => a.Status != "Đã giải quyết")
                .OrderByDescending(a => a.CreatedAt)
                .ToList(),
            RelatedBatches = await _db.Batches
                .Include(b => b.Product)
                .Include(b => b.BatchQRCodes)
                .Where(b => b.ProductId == batch.ProductId && b.BatchId != batch.BatchId)
                .OrderByDescending(b => b.CreatedAt)
                .Take(4)
                .ToListAsync(),
            ProducerOtherProducts = await _db.Products
                .Where(p => p.IsActive && p.ProductId != batch.ProductId && p.Batches.Any(b => b.ProducerId == batch.ProducerId))
                .OrderBy(p => p.ProductId)
                .Take(4)
                .ToListAsync()
        };

        return View(vm);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> History()
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var list = await _db.UserScanHistories
            .Include(h => h.Batch)
                .ThenInclude(b => b!.Product)
                    .ThenInclude(p => p!.Category)
            .Include(h => h.Batch)
                .ThenInclude(b => b!.Producer)
            .Include(h => h.Batch)
                .ThenInclude(b => b!.RecallCases)
            .Include(h => h.QRCode)
            .Where(h => h.UserId == userId)
            .OrderByDescending(h => h.ScannedAt)
            .ToListAsync();

        return View(list);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHistoryItem(int id)
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var item = await _db.UserScanHistories.FirstOrDefaultAsync(h => h.ScanHistoryId == id && h.UserId == userId);
        if (item != null)
        {
            _db.UserScanHistories.Remove(item);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa mục này khỏi lịch sử quét.";
        }
        return RedirectToAction(nameof(History));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearHistory()
    {
        string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        var items = await _db.UserScanHistories.Where(h => h.UserId == userId).ToListAsync();
        if (items.Any())
        {
            _db.UserScanHistories.RemoveRange(items);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã xóa toàn bộ lịch sử sản phẩm đã quét.";
        }
        return RedirectToAction(nameof(History));
    }

    [HttpGet]
    public IActionResult QrSvg(string text, string color = "#0B3B24")
    {
        if (string.IsNullOrWhiteSpace(text))
            text = $"{Request.Scheme}://{Request.Host}";
        var svg = QrCodeSvgGenerator.GenerateSvg(text, color);
        return Content(svg, "image/svg+xml", Encoding.UTF8);
    }
}