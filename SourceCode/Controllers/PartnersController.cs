using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using AgriTraceSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

/// <summary>
/// Quản lý trang công khai của các doanh nghiệp, hợp tác xã và đơn vị liên kết
/// </summary>
public class PartnersController : Controller
{
    private readonly ApplicationDbContext _db;

    public PartnersController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? type)
    {
        var query = _db.Organizations
            .Include(o => o.ProducedBatches)
            .Include(o => o.Users)
            .Where(o => o.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(o => o.OrganizationType == type);
        }

        ViewBag.SelectedType = type;
        var list = await query.OrderBy(o => o.OrganizationId).ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Profile(int id)
    {
        var org = await _db.Organizations
            .Include(o => o.Users)
            .FirstOrDefaultAsync(o => o.OrganizationId == id);

        if (org == null)
            return NotFound();

        var batches = await _db.Batches
            .Include(b => b.Product)
            .Include(b => b.BatchQRCodes)
            .Where(b => b.ProducerId == id)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        var products = batches
            .Where(b => b.Product != null)
            .Select(b => b.Product!)
            .DistinctBy(p => p.ProductId)
            .ToList();

        var diary = await _db.CultivationRecords
            .Include(c => c.Batch)
                .ThenInclude(b => b!.Product)
            .Include(c => c.Performer)
            .Where(c => c.Batch != null && c.Batch.ProducerId == id)
            .OrderByDescending(c => c.ActivityDate)
            .Take(12)
            .ToListAsync();

        string profileUrl = $"{Request.Scheme}://{Request.Host}/Partners/Profile/{id}";

        var vm = new PartnerProfileViewModel
        {
            Organization = org,
            ProfileQrSvg = QrCodeSvgGenerator.GenerateSvg(profileUrl),
            Products = products,
            Batches = batches,
            RecentDiaryEntries = diary,
            InspectionCount = await _db.QualityInspections.CountAsync(i => i.InspectorOrganizationId == id || (i.Batch != null && i.Batch.ProducerId == id)),
            TransferCount = await _db.BatchTransfers.CountAsync(t => t.FromOrganizationId == id || t.ToOrganizationId == id)
        };

        return View(vm);
    }
}
