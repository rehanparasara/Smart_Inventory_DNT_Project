using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using SmartInventory.Filters;
using SmartInventory.Repositories;

namespace SmartInventory.Controllers;

/// <summary>Purchase/stock entry module with a full audit trail (Admin only).</summary>
[SessionAuthorize(SD.RoleAdmin)]
public class StockController : Controller
{
    private readonly StockRepository _stock;
    private readonly ProductRepository _products;

    public StockController(StockRepository stock, ProductRepository products)
    {
        _stock = stock;
        _products = products;
    }

    public class AddStockViewModel
    {
        [Required(ErrorMessage = "Select a product.")]
        [Display(Name = "Product")]
        public int ProductId { get; set; }

        [Required, Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; }

        [Display(Name = "Reference No")]
        public string? ReferenceNo { get; set; }

        public string? Remarks { get; set; }
    }

    public IActionResult Index(int? productFilter)
    {
        ViewBag.ProductOptions = new SelectList(
            _products.Search(null).OrderBy(p => p.Name), "ProductId", "Name");
        ViewBag.ProductFilter = productFilter ?? 0;
        ViewBag.Transactions = _stock.GetTransactions(productFilter);
        return View(new AddStockViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Add(AddStockViewModel form, int? productFilter)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.ProductOptions = new SelectList(
                _products.Search(null).OrderBy(p => p.Name), "ProductId", "Name");
            ViewBag.ProductFilter = productFilter ?? 0;
            ViewBag.Transactions = _stock.GetTransactions(productFilter);
            return View("Index", form);
        }

        var userId = HttpContext.Session.GetInt32(SD.SessionUserId) ?? 0;
        _stock.AddStock(form.ProductId, form.Quantity, form.ReferenceNo, form.Remarks, userId);

        TempData["success"] = "Stock added successfully. Inventory has been updated.";
        return RedirectToAction(nameof(Index), new { productFilter });
    }
}
