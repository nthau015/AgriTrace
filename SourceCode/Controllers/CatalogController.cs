using AgriTraceSystem.Data;
using AgriTraceSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriTraceSystem.Controllers;

/// <summary>
/// Hiển thị danh mục sản phẩm có lọc, tìm kiếm, phân trang và chi tiết sản phẩm
/// </summary>
public class CatalogController : Controller
{
    private readonly ApplicationDbContext _db;
    private const int PageSize = 6;

    public CatalogController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? categoryId, string? q, int page = 1)
    {
        if (page < 1) page = 1;

        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Batches)
                .ThenInclude(b => b.BatchQRCodes)
            .Where(p => p.IsActive)
            .AsQueryable();

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var kw = q.Trim().ToLower();
            query = query.Where(p =>
                p.ProductName.ToLower().Contains(kw) ||
                (p.Description != null && p.Description.ToLower().Contains(kw)) ||
                (p.CertificationStandard != null && p.CertificationStandard.ToLower().Contains(kw)));
        }

        int totalItems = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)PageSize));
        if (page > totalPages) page = totalPages;

        var items = await query
            .OrderBy(p => p.ProductId)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var vm = new CatalogListViewModel
        {
            Products = items,
            Categories = await _db.ProductCategories.OrderBy(c => c.CategoryName).ToListAsync(),
            SelectedCategoryId = categoryId,
            SearchKeyword = q,
            CurrentPage = page,
            TotalPages = totalPages,
            TotalItems = totalItems
        };

        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Batches.OrderByDescending(b => b.CreatedAt))
                .ThenInclude(b => b.Producer)
            .Include(p => p.Batches)
                .ThenInclude(b => b.BatchQRCodes)
            .Include(p => p.Batches)
                .ThenInclude(b => b.QualityInspections)
            .FirstOrDefaultAsync(p => p.ProductId == id);

        if (product == null)
            return NotFound();

        return View(product);
    }
}
