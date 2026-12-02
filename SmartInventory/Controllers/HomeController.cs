using Microsoft.AspNetCore.Mvc;
using SmartInventory.Filters;
using SmartInventory.Repositories;
using SmartInventory.ViewModels;

namespace SmartInventory.Controllers;

[SessionAuthorize]
public class HomeController : Controller
{
    private readonly DashboardRepository _dashboard;
    private readonly ProductRepository _products;

    public HomeController(DashboardRepository dashboard, ProductRepository products)
    {
        _dashboard = dashboard;
        _products = products;
    }

    public IActionResult Index()
    {
        var model = _dashboard.Build();
        model.LowStock = _products.GetLowStock()
            .Where(p => p.IsLowStock)
            .Select(p => new LowStockRow
            {
                ProductId = p.ProductId,
                SKU = p.SKU,
                Name = p.Name,
                StockQty = p.StockQty,
                ReorderLevel = p.ReorderLevel,
            })
            .OrderBy(p => p.StockQty)
            .ToList();

        return View(model);
    }

    /// <summary>Friendly error page (configured via UseExceptionHandler).</summary>
    [SkipSessionAuthorize]
    public IActionResult Error() => View();
}
