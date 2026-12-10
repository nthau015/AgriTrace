using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var vm = new HomeLandingViewModel
        {
            TotalBatches = await _db.Batches.CountAsync(),
            TotalProducts = await _db.Products.CountAsync(p => p.IsActive),
            TotalOrganizations = await _db.Organizations.CountAsync(o => o.IsActive),
            VerifiedInspections = await _db.QualityInspections.CountAsync(i => i.Result == "Đạt"),
            ActiveRecallsCount = await _db.RecallCases.CountAsync(r => r.Status == "Đang thu hồi"),
            Categories = await _db.ProductCategories
                .Include(c => c.Products)
                .OrderBy(c => c.CategoryId)
                .ToListAsync(),
            FeaturedProducts = await _db.Products
                .Include(p => p.Category)
                .Include(p => p.Batches)
                    .ThenInclude(b => b.BatchQRCodes)
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.Batches.Count)
                .Take(6)
                .ToListAsync(),
            LatestBatches = await _db.Batches
                .Include(b => b.Product)
                .Include(b => b.Producer)
                .Include(b => b.BatchQRCodes)
                .OrderByDescending(b => b.CreatedAt)
                .Take(6)
                .ToListAsync(),
            ActiveRecalls = await _db.RecallCases
                .Include(r => r.Batch)
                    .ThenInclude(b => b!.Product)
                .Include(r => r.Batch)
                    .ThenInclude(b => b!.Producer)
                .Include(r => r.Batch)
                    .ThenInclude(b => b!.BatchQRCodes)
                .Where(r => r.Status == "Đang thu hồi")
                .OrderByDescending(r => r.StartDate)
                .ToListAsync(),
            FeaturedProducers = await _db.Organizations
                .Include(o => o.ProducedBatches)
                .Where(o => o.IsActive && o.OrganizationType == "Cơ sở sản xuất")
                .Take(4)
                .ToListAsync()
        };

        return View(vm);
    }

    public IActionResult Error()
    {
        return View();
    }
}
